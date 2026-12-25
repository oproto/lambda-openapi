#nullable enable
using System.Text.Json;
using Microsoft.CodeAnalysis.CSharp;
using Oproto.Lambda.OpenApi.SourceGenerator;

namespace Oproto.Lambda.OpenApi.Tests;

/// <summary>
/// Constructed generic types need distinct schema names, and static members are not part of a schema.
/// Found by merging vendors and timetracking: both emitted a schema named "Optional" (for Optional&lt;decimal&gt; and
/// Optional&lt;string&gt;), and each contained the static Undefined member, so the schema referred to itself.
/// </summary>
public class GenericSchemaNameTests
{
    private const string Source = @"
using Amazon.Lambda.Annotations;
using Amazon.Lambda.Annotations.APIGateway;

public readonly struct Optional<T>
{
    public static readonly Optional<T> Undefined = default;
    public static Optional<T> Shared { get; } = default;
    public T? Value { get; init; }
    public bool IsSet { get; init; }
}

public class Money
{
    public Optional<decimal> Amount { get; set; }
    public Optional<decimal> Fee { get; set; }
    public Optional<string> Label { get; set; }
    public Optional<string> Note { get; set; }
}

public class Functions
{
    [LambdaFunction]
    [HttpApi(LambdaHttpMethod.Get, ""/money"")]
    public Money Get() => new();

    [LambdaFunction]
    [HttpApi(LambdaHttpMethod.Get, ""/money2"")]
    public Money Get2() => new();
}";

    [Fact]
    public void ConstructedGenerics_GetOneSchemaPerTypeArgument()
    {
        var schemas = Generate().RootElement.GetProperty("components").GetProperty("schemas");
        var names = schemas.EnumerateObject().Select(p => p.Name).ToList();

        Assert.DoesNotContain("Optional", names);
        Assert.Contains("OptionalOfDecimal", names);
        Assert.Contains("OptionalOfString", names);
    }

    [Fact]
    public void StaticMembers_AreNotSchemaProperties()
    {
        var schemas = Generate().RootElement.GetProperty("components").GetProperty("schemas");
        foreach (var name in new[] { "OptionalOfDecimal", "OptionalOfString" })
        {
            var props = schemas.GetProperty(name).GetProperty("properties").EnumerateObject().Select(p => p.Name).ToList();
            Assert.DoesNotContain("Undefined", props);
            Assert.DoesNotContain("Shared", props);
            Assert.Contains("Value", props);
        }
    }

    private static JsonDocument Generate()
    {
        var compilation = CompilerHelper.CreateCompilation(Source);
        var driver = CSharpGeneratorDriver.Create(new OpenApiSpecGenerator());
        driver.RunGeneratorsAndUpdateCompilation(compilation, out var output, out var diagnostics);
        Assert.DoesNotContain(diagnostics, d => d.Id == "OPENAPI001");

        var generated = output.SyntaxTrees.Select(t => t.ToString()).First(t => t.Contains("OpenApiOutput"));
        var start = generated.IndexOf("@\"", StringComparison.Ordinal) + 2;
        var end = generated.IndexOf("\", \"openapi.json\"", StringComparison.Ordinal);
        return JsonDocument.Parse(generated[start..end].Replace("\"\"", "\""));
    }
}
