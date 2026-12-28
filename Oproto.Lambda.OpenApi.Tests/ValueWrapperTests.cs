#nullable enable
using System.Text.Json;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Oproto.Lambda.OpenApi.SourceGenerator;

namespace Oproto.Lambda.OpenApi.Tests;

/// <summary>
/// A marked value wrapper is described as its type argument and is never required.
/// </summary>
public class ValueWrapperTests
{
    private const string Usings = @"
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using Amazon.Lambda.Annotations;
using Amazon.Lambda.Annotations.APIGateway;
using Oproto.Lambda.OpenApi.Attributes;
";

    private const string Types = @"
[OpenApiValueWrapper]
public readonly struct Patch<T> { public bool IsSet { get; } public T Value { get; } }

public enum Color { Red, Blue }
public class Address { public string City { get; set; } = """"; }
public class Page<T> { public int Total { get; set; } public T Item { get; set; } = default!; }
";

    private const string Functions = @"
public class Functions
{
    [LambdaFunction]
    [HttpApi(LambdaHttpMethod.Post, ""/orders"")]
    public Order Update([FromBody] Order body) => body;
}";

    private static (JsonDocument Doc, IReadOnlyList<Diagnostic> Diagnostics) Run(string source, string assemblyAttributes = "")
    {
        var compilation = CompilerHelper.CreateCompilation(Usings + assemblyAttributes + Types + source);
        var driver = CSharpGeneratorDriver.Create(new OpenApiSpecGenerator());
        driver.RunGeneratorsAndUpdateCompilation(compilation, out var output, out var diagnostics);
        Assert.DoesNotContain(diagnostics, d => d.Id == "OPENAPI001");

        var generated = output.SyntaxTrees.Select(t => t.ToString()).First(t => t.Contains("OpenApiOutput"));
        var start = generated.IndexOf("@\"", StringComparison.Ordinal) + 2;
        var end = generated.IndexOf("\", \"openapi.json\"", StringComparison.Ordinal);
        return (JsonDocument.Parse(generated[start..end].Replace("\"\"", "\"")), diagnostics);
    }

    private static JsonElement Schema(JsonDocument doc, string name) =>
        doc.RootElement.GetProperty("components").GetProperty("schemas").GetProperty(name);

    private static string[] SchemaNames(JsonDocument doc) =>
        doc.RootElement.GetProperty("components").GetProperty("schemas").EnumerateObject().Select(p => p.Name).ToArray();

    private static bool IsRequired(JsonElement schema, string property) =>
        schema.TryGetProperty("required", out var r) && r.EnumerateArray().Any(v => v.GetString() == property);

    [Fact]
    public void Wrapper_IsDescribedAsTheTypeArgument_AndNeverDefined()
    {
        var (doc, _) = Run(@"
public class Order
{
    public Patch<int> Count { get; set; }
    public Patch<int?> Limit { get; set; }
    public Patch<string> Name { get; set; }
    public Patch<string?> Note { get; set; }
    public Patch<Color> Color { get; set; }
    public Patch<Address> Home { get; set; }
    public Patch<List<Address>> Others { get; set; }
    public Patch<Dictionary<string, int>> Counts { get; set; }
}" + Functions);

        var order = Schema(doc, "Order");
        var props = order.GetProperty("properties");

        Assert.Equal("integer", props.GetProperty("Count").GetProperty("type").GetString());
        Assert.False(props.GetProperty("Count").TryGetProperty("nullable", out _));
        Assert.True(props.GetProperty("Limit").GetProperty("nullable").GetBoolean());
        Assert.Equal("string", props.GetProperty("Name").GetProperty("type").GetString());
        Assert.False(props.GetProperty("Name").TryGetProperty("nullable", out _));
        Assert.True(props.GetProperty("Note").GetProperty("nullable").GetBoolean());
        Assert.Equal(new[] { "Red", "Blue" },
            props.GetProperty("Color").GetProperty("enum").EnumerateArray().Select(v => v.GetString()!).ToArray());
        Assert.Contains("Address", props.GetProperty("Home").ToString());
        Assert.Equal("array", props.GetProperty("Others").GetProperty("type").GetString());
        Assert.Contains("Address", props.GetProperty("Others").GetProperty("items").ToString());
        Assert.Equal("object", props.GetProperty("Counts").GetProperty("type").GetString());
        Assert.Equal("integer", props.GetProperty("Counts").GetProperty("additionalProperties").GetProperty("type").GetString());

        Assert.DoesNotContain(SchemaNames(doc), n => n.StartsWith("Patch"));
        Assert.DoesNotContain("IsSet", doc.RootElement.ToString());
    }

    [Fact]
    public void NullableComplexArgument_KeepsTheReferenceAndIsNullable()
    {
        var (doc, _) = Run(@"
public class Order { public Patch<Address?> Home { get; set; } }" + Functions);

        var home = Schema(doc, "Order").GetProperty("properties").GetProperty("Home");
        Assert.True(home.GetProperty("nullable").GetBoolean());
        Assert.Contains("Address", home.ToString());
    }

    [Fact]
    public void WrapperProperty_IsNeverRequired()
    {
        var (doc, _) = Run(@"
public class Order
{
    public required Patch<string> Name { get; set; }
    [Required] public Patch<int> Count { get; set; }
    [OpenApiSchema(Required = true)] public Patch<int> Other { get; set; }
}" + Functions);

        var order = Schema(doc, "Order");
        foreach (var name in new[] { "Name", "Count", "Other" })
            Assert.False(IsRequired(order, name), name);
    }

    [Fact]
    public void WrapperProperty_KeepsItsOwnSchemaAttributes()
    {
        var (doc, _) = Run(@"
public class Order
{
    [OpenApiSchema(Description = ""The name"", MaxLength = 10)]
    public Patch<string> Name { get; set; }
}" + Functions);

        var name = Schema(doc, "Order").GetProperty("properties").GetProperty("Name");
        Assert.Equal("The name", name.GetProperty("description").GetString());
        Assert.Equal(10, name.GetProperty("maxLength").GetInt32());
    }

    [Fact]
    public void UnmarkedGeneric_IsUnchanged()
    {
        var (doc, _) = Run(@"
public class Order { public Page<string> Items { get; set; } = new(); }" + Functions);

        Assert.Contains("PageOfString", SchemaNames(doc));
        Assert.True(Schema(doc, "PageOfString").GetProperty("properties").TryGetProperty("Total", out _));
    }

    [Fact]
    public void AssemblyAttribute_MarksAnUnboundGeneric()
    {
        var (doc, _) = Run(@"
public readonly struct Maybe<T> { public T Value { get; } }

public class Order { public Maybe<int> Count { get; set; } }" + Functions,
            "[assembly: OpenApiValueWrapperType(typeof(Maybe<>))]");

        Assert.Equal("integer",
            Schema(doc, "Order").GetProperty("properties").GetProperty("Count").GetProperty("type").GetString());
        Assert.DoesNotContain(SchemaNames(doc), n => n.StartsWith("Maybe"));
    }

    [Fact]
    public void MarkerOnAWrongShape_ReportsAWarningAndChangesNothing()
    {
        var (doc, diagnostics) = Run(@"
[OpenApiValueWrapper]
public class Plain { public string Value { get; set; } = """"; }

[OpenApiValueWrapper]
public class Pair<A, B> { public A First { get; set; } = default!; public B Second { get; set; } = default!; }

public class Other { public int X { get; set; } }

public class Order
{
    public Plain P { get; set; } = new();
    public Pair<int, string> Q { get; set; } = new();
}" + Functions,
            "[assembly: OpenApiValueWrapperType(typeof(Other))]");

        var warnings = diagnostics.Where(d => d.Id == "OPENAPI002").ToList();
        Assert.Equal(3, warnings.Count);
        Assert.All(warnings, w => Assert.Equal(DiagnosticSeverity.Warning, w.Severity));

        Assert.Contains("Plain", SchemaNames(doc));
        Assert.Contains("PairOfInt32AndString", SchemaNames(doc));
    }

    [Fact]
    public void Wrapper_InAResponseAndANestedModel()
    {
        var (doc, _) = Run(@"
public class Inner { public Patch<int> Count { get; set; } }
public class Order { public Inner Inner { get; set; } = new(); public Patch<string> Name { get; set; } }" + Functions);

        Assert.Equal("integer",
            Schema(doc, "Inner").GetProperty("properties").GetProperty("Count").GetProperty("type").GetString());
        var response = doc.RootElement.GetProperty("paths").ToString();
        Assert.Contains("Order", response);
    }

    [Fact]
    public void Wrapper_AsAQueryParameter_IsNotRequired()
    {
        var (doc, _) = Run(@"
public class Order { public string Id { get; set; } = """"; }
public class Functions
{
    [LambdaFunction]
    [HttpApi(LambdaHttpMethod.Get, ""/orders"")]
    public Order Get([FromQuery] Patch<int> limit, [FromQuery] int offset) => new();
}");

        var parameters = doc.RootElement.GetProperty("paths").GetProperty("/orders").GetProperty("get")
            .GetProperty("parameters").EnumerateArray().ToList();
        var limit = parameters.Single(p => p.GetProperty("name").GetString() == "limit");
        var offset = parameters.Single(p => p.GetProperty("name").GetString() == "offset");

        Assert.False(limit.TryGetProperty("required", out var r) && r.GetBoolean());
        Assert.Equal("integer", limit.GetProperty("schema").GetProperty("type").GetString());
        Assert.True(offset.GetProperty("required").GetBoolean());
    }

    [Fact]
    public void Patch_HasARequestBody_AndItsExampleHasNoWrapperMembers()
    {
        var (doc, _) = Run(@"
public class Order
{
    public Patch<string?> Note { get; set; }
    public Patch<int> Count { get; set; }
}
public class Functions
{
    [LambdaFunction]
    [HttpApi(LambdaHttpMethod.Patch, ""/orders/{id}"")]
    public Order Update(string id, [FromBody] Order body) => body;
}");

        var body = doc.RootElement.GetProperty("paths").GetProperty("/orders/{id}").GetProperty("patch")
            .GetProperty("requestBody");
        var content = body.GetProperty("content").GetProperty("application/json");
        Assert.Contains("Order", content.GetProperty("schema").ToString());

        if (content.TryGetProperty("example", out var example))
        {
            Assert.DoesNotContain("IsSet", example.ToString());
            Assert.DoesNotContain("Value", example.ToString());
        }
    }

    [Fact]
    public void ComposedExample_UsesTheTypeArgument()
    {
        var (doc, _) = Run(@"
public class Order
{
    [OpenApiSchema(Example = ""42"")]
    public Patch<int> Count { get; set; }
    public Patch<string?> Note { get; set; }
    public Patch<bool> Active { get; set; }
}" + Functions,
            "[assembly: OpenApiExampleConfig(ComposeFromProperties = true, GenerateDefaults = true)]");

        var example = doc.RootElement.GetProperty("paths").GetProperty("/orders").GetProperty("post")
            .GetProperty("requestBody").GetProperty("content").GetProperty("application/json")
            .GetProperty("example");

        Assert.Equal(JsonValueKind.Number, example.GetProperty("count").ValueKind);
        Assert.Equal(42, example.GetProperty("count").GetInt32());
        Assert.Equal(JsonValueKind.String, example.GetProperty("note").ValueKind);
        Assert.True(example.GetProperty("active").ValueKind is JsonValueKind.True or JsonValueKind.False);
    }
}
