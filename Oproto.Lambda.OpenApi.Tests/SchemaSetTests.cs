#nullable enable
using System.Text.Json;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Oproto.Lambda.OpenApi.SourceGenerator;

namespace Oproto.Lambda.OpenApi.Tests;

/// <summary>
/// A project with [assembly: OpenApiSchemaSet] defines the external types it can see, so it owns them. Its
/// specification needs no functions.
/// </summary>
public class SchemaSetTests
{
    private const string Header = @"
using Amazon.Lambda.Annotations;
using Amazon.Lambda.Annotations.APIGateway;
using Oproto.Lambda.OpenApi.Attributes;
";

    private const string SharedModels = @"
using Oproto.Lambda.OpenApi.Attributes;

namespace Shared.Models
{
    public class Address { public string City { get; set; } = """"; }

    [OpenApiExternal]
    public class Phone { public string Number { get; set; } = """"; }

    [OpenApiExternal]
    public class Contact
    {
        public string Email { get; set; } = """";
        public Address Home { get; set; } = new();
        public Phone Mobile { get; set; } = new();
    }

    [OpenApiExternal]
    public enum Kind { Person, Company }

    [OpenApiExternal]
    public class Page<T> { public int Total { get; set; } }

    public class NotMarked { public string Name { get; set; } = """"; }
}";

    private static JsonDocument Run(Compilation compilation)
    {
        var driver = CSharpGeneratorDriver.Create(new OpenApiSpecGenerator());
        driver.RunGeneratorsAndUpdateCompilation(compilation, out var output, out var diagnostics);
        Assert.DoesNotContain(diagnostics, d => d.Id == "OPENAPI001");

        var generated = output.SyntaxTrees.Select(t => t.ToString()).First(t => t.Contains("OpenApiOutput"));
        var start = generated.IndexOf("@\"", StringComparison.Ordinal) + 2;
        var end = generated.IndexOf("\", \"openapi.json\"", StringComparison.Ordinal);
        return JsonDocument.Parse(generated[start..end].Replace("\"\"", "\""));
    }

    /// <summary>The shared models as a referenced assembly.</summary>
    private static Compilation WithSharedAssembly(string source)
    {
        var shared = CompilerHelper.CreateCompilation(SharedModels);
        using var stream = new MemoryStream();
        var emitted = shared.Emit(stream);
        Assert.True(emitted.Success, string.Join("; ", emitted.Diagnostics.Where(d => d.Severity == DiagnosticSeverity.Error)));
        var reference = MetadataReference.CreateFromImage(stream.ToArray());

        return CompilerHelper.CreateCompilation(Header + source).AddReferences(reference);
    }

    private static string[] SchemaNames(JsonDocument doc) =>
        doc.RootElement.TryGetProperty("components", out var c) && c.TryGetProperty("schemas", out var s)
            ? s.EnumerateObject().Select(p => p.Name).ToArray()
            : Array.Empty<string>();

    private static JsonElement Schema(JsonDocument doc, string name) =>
        doc.RootElement.GetProperty("components").GetProperty("schemas").GetProperty(name);

    [Fact]
    public void TheProject_DefinesTheExternalTypesOfAReferencedAssembly_WithoutFunctions()
    {
        var doc = Run(WithSharedAssembly("[assembly: OpenApiSchemaSet]"));

        var names = SchemaNames(doc);
        Assert.Contains("Contact", names);
        Assert.Contains("Phone", names);
        Assert.Contains("Kind", names);
        Assert.Contains("Address", names);          // used by Contact
        Assert.DoesNotContain("NotMarked", names);  // not external and not used
        Assert.DoesNotContain(names, n => n.StartsWith("Page"));  // generic: not defined
        Assert.Empty(doc.RootElement.GetProperty("paths").EnumerateObject());
    }

    [Fact]
    public void TheDefinitionHasTheMembers_AndAnotherExternalTypeIsAReference()
    {
        var doc = Run(WithSharedAssembly("[assembly: OpenApiSchemaSet]"));

        var contact = Schema(doc, "Contact").GetProperty("properties");
        Assert.True(contact.TryGetProperty("Email", out _));
        Assert.Equal("#/components/schemas/Phone", contact.GetProperty("Mobile").GetProperty("$ref").GetString());
        Assert.True(Schema(doc, "Phone").GetProperty("properties").TryGetProperty("Number", out _));
        Assert.Equal("string", Schema(doc, "Kind").GetProperty("type").GetString());
    }

    [Fact]
    public void TheOwner_DoesNotListItsSchemasAsExternal()
    {
        var doc = Run(WithSharedAssembly("[assembly: OpenApiSchemaSet]"));

        Assert.False(doc.RootElement.TryGetProperty("x-external-schemas", out _));
    }

    [Fact]
    public void ATypeOfTheProjectItself_IsDefined()
    {
        var doc = Run(CompilerHelper.CreateCompilation(Header + @"
[assembly: OpenApiSchemaSet]

[OpenApiExternal]
public class Tenant { public string Name { get; set; } = """"; }
"));

        Assert.Equal(new[] { "Tenant" }, SchemaNames(doc));
    }

    [Fact]
    public void AssemblyAttribute_AddsATypeThatCannotCarryTheAttribute()
    {
        var doc = Run(CompilerHelper.CreateCompilation(Header + @"
[assembly: OpenApiSchemaSet]
[assembly: OpenApiExternalType(typeof(Tenant), Name = ""TenantRef"")]

public class Tenant { public string Name { get; set; } = """"; }
"));

        Assert.Equal(new[] { "TenantRef" }, SchemaNames(doc));
    }

    [Fact]
    public void FunctionsThatUseTheType_AreNotExternalReferencesEither()
    {
        var doc = Run(WithSharedAssembly(@"
[assembly: OpenApiSchemaSet]

public class Functions
{
    [LambdaFunction]
    [HttpApi(LambdaHttpMethod.Get, ""/contacts"")]
    public Shared.Models.Contact Get() => new();
}"));

        Assert.Contains("Contact", SchemaNames(doc));
        Assert.Single(doc.RootElement.GetProperty("paths").EnumerateObject());
        Assert.False(doc.RootElement.TryGetProperty("x-external-schemas", out _));
    }

    [Fact]
    public void WithoutTheAttribute_ThereIsNoSpecificationForAProjectWithoutFunctions()
    {
        var compilation = WithSharedAssembly("public class Nothing { }");
        var driver = CSharpGeneratorDriver.Create(new OpenApiSpecGenerator());
        driver.RunGeneratorsAndUpdateCompilation(compilation, out var output, out _);

        Assert.DoesNotContain(output.SyntaxTrees, t => t.ToString().Contains("OpenApiOutput"));
    }
}
