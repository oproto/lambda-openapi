#nullable enable
using System.Text.Json;
using Microsoft.CodeAnalysis.CSharp;
using Oproto.Lambda.OpenApi.SourceGenerator;

namespace Oproto.Lambda.OpenApi.Tests;

/// <summary>
/// An external type is referenced by name and not defined. The name is listed in x-external-schemas.
/// </summary>
public class ExternalSchemaGenerationTests
{
    private const string Header = @"
using Amazon.Lambda.Annotations;
using Amazon.Lambda.Annotations.APIGateway;
using Oproto.Lambda.OpenApi.Attributes;
";

    private const string Functions = @"
public class Functions
{
    [LambdaFunction]
    [HttpApi(LambdaHttpMethod.Get, ""/orders"")]
    public Order Get() => new();
}";

    private static JsonDocument Generate(string source)
    {
        var compilation = CompilerHelper.CreateCompilation(Header + source);
        var driver = CSharpGeneratorDriver.Create(new OpenApiSpecGenerator());
        driver.RunGeneratorsAndUpdateCompilation(compilation, out var output, out var diagnostics);
        Assert.DoesNotContain(diagnostics, d => d.Id == "OPENAPI001");

        var generated = output.SyntaxTrees.Select(t => t.ToString()).First(t => t.Contains("OpenApiOutput"));
        var start = generated.IndexOf("@\"", StringComparison.Ordinal) + 2;
        var end = generated.IndexOf("\", \"openapi.json\"", StringComparison.Ordinal);
        return JsonDocument.Parse(generated[start..end].Replace("\"\"", "\""));
    }

    private static string[] SchemaNames(JsonDocument doc) =>
        doc.RootElement.TryGetProperty("components", out var c) && c.TryGetProperty("schemas", out var s)
            ? s.EnumerateObject().Select(p => p.Name).ToArray()
            : Array.Empty<string>();

    private static string[] Externals(JsonDocument doc) =>
        doc.RootElement.TryGetProperty("x-external-schemas", out var e)
            ? e.EnumerateArray().Select(v => v.GetString()!).ToArray()
            : Array.Empty<string>();

    [Fact]
    public void ExternalType_IsReferencedNotDefined_AndItsMembersAreNotVisited()
    {
        var doc = Generate(@"
public class Address { public string City { get; set; } = """"; }

[OpenApiExternal]
public class Contact
{
    public string Email { get; set; } = """";
    public Address Home { get; set; } = new();
}

public class Order
{
    public string Id { get; set; } = """";
    public Contact Customer { get; set; } = new();
    public Contact Billing { get; set; } = new();
}" + Functions);

        var names = SchemaNames(doc);
        Assert.Contains("Order", names);
        Assert.DoesNotContain("Contact", names);
        Assert.DoesNotContain("Address", names);
        Assert.Equal(new[] { "Contact" }, Externals(doc));

        var order = doc.RootElement.GetProperty("components").GetProperty("schemas").GetProperty("Order").GetProperty("properties");
        Assert.Equal("#/components/schemas/Contact", order.GetProperty("Customer").GetProperty("$ref").GetString());
        Assert.Equal("#/components/schemas/Contact", order.GetProperty("Billing").GetProperty("$ref").GetString());
    }

    [Fact]
    public void ExternalType_AsTheResponse_IsAReference()
    {
        var doc = Generate(@"
[OpenApiExternal]
public class Order { public string Id { get; set; } = """"; }
" + Functions);

        Assert.DoesNotContain("Order", SchemaNames(doc));
        Assert.Equal(new[] { "Order" }, Externals(doc));
        Assert.Contains("#/components/schemas/Order", doc.RootElement.GetProperty("paths").ToString());
    }

    [Fact]
    public void ExplicitName_IsUsed()
    {
        var doc = Generate(@"
[OpenApiExternal(""CustomerContact"")]
public class Contact { public string Email { get; set; } = """"; }

public class Order { public Contact Customer { get; set; } = new(); }
" + Functions);

        Assert.Equal(new[] { "CustomerContact" }, Externals(doc));
    }

    [Fact]
    public void AssemblyAttribute_MarksATypeThatCannotCarryTheAttribute()
    {
        var doc = Generate(@"
[assembly: OpenApiExternalType(typeof(Contact))]

public class Contact { public string Email { get; set; } = """"; }
public class Order { public Contact Customer { get; set; } = new(); }
" + Functions);

        Assert.DoesNotContain("Contact", SchemaNames(doc));
        Assert.Equal(new[] { "Contact" }, Externals(doc));
    }

    [Fact]
    public void UnboundGenericAssemblyAttribute_MarksEveryConstruction()
    {
        var doc = Generate(@"
[assembly: OpenApiExternalType(typeof(Optional<>))]

public readonly struct Optional<T> { public T? Value { get; init; } }

public class Order
{
    public Optional<decimal> Amount { get; set; }
    public Optional<string> Label { get; set; }
}
" + Functions);

        Assert.Equal(new[] { "OptionalOfDecimal", "OptionalOfString" }, Externals(doc));
        Assert.DoesNotContain(SchemaNames(doc), n => n.StartsWith("Optional"));
    }

    [Fact]
    public void ExternalEnum_IsReferenced()
    {
        var doc = Generate(@"
[OpenApiExternal]
public enum Status { Open, Closed }

public class Order { public Status Status { get; set; } }
" + Functions);

        Assert.DoesNotContain("Status", SchemaNames(doc));
        Assert.Equal(new[] { "Status" }, Externals(doc));
    }

    [Fact]
    public void TheExtension_SurvivesMoreThanOneFunctionClass()
    {
        var doc = Generate(@"
[OpenApiExternal]
public class Contact { public string Email { get; set; } = """"; }

public class Order { public Contact Customer { get; set; } = new(); }

public class Functions
{
    [LambdaFunction]
    [HttpApi(LambdaHttpMethod.Get, ""/orders"")]
    public Order Get() => new();
}

public class MoreFunctions
{
    [LambdaFunction]
    [HttpApi(LambdaHttpMethod.Get, ""/orders2"")]
    public Order Get2() => new();
}");

        Assert.Equal(2, doc.RootElement.GetProperty("paths").EnumerateObject().Count());
        Assert.Equal(new[] { "Contact" }, Externals(doc));
    }

    [Fact]
    public void WithoutExternalTypes_ThereIsNoExtension()
    {
        var doc = Generate(@"
public class Contact { public string Email { get; set; } = """"; }
public class Order { public Contact Customer { get; set; } = new(); }
" + Functions);

        Assert.False(doc.RootElement.TryGetProperty("x-external-schemas", out _));
        Assert.Contains("Contact", SchemaNames(doc));
    }
}
