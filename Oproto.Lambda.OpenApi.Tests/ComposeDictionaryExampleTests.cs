#nullable enable
using System.Text.Json;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Oproto.Lambda.OpenApi.SourceGenerator;

namespace Oproto.Lambda.OpenApi.Tests;

/// <summary>
/// Regression tests for GitHub issue #40: dictionary properties with ComposeFromProperties = true
/// silently dropped the whole function class.
/// </summary>
public class ComposeDictionaryExampleTests
{
    [Theory]
    [InlineData("Dictionary<string, string>")]
    [InlineData("Dictionary<string, string>?")]
    [InlineData("IDictionary<string, string>")]
    [InlineData("IReadOnlyDictionary<string, string>")]
    public void DictionaryProperty_KeepsPathAndComposesExample(string propertyType)
    {
        var source = $@"
#nullable enable
using System.Collections.Generic;
using Amazon.Lambda.Annotations;
using Amazon.Lambda.Annotations.APIGateway;

[assembly: Oproto.Lambda.OpenApi.Attributes.OpenApiExampleConfig(ComposeFromProperties = true)]

public record TestRequest(string Name, {propertyType} Tags);
public class TestResponse {{ public int Id {{ get; set; }} }}

public class TestFunctions
{{
    [LambdaFunction]
    [RestApi(LambdaHttpMethod.Post, ""/items"")]
    public TestResponse CreateItem([FromBody] TestRequest request) => new TestResponse();
}}";

        var compilation = CompilerHelper.CreateCompilation(source);
        var driver = CSharpGeneratorDriver.Create(new OpenApiSpecGenerator());
        driver.RunGeneratorsAndUpdateCompilation(compilation, out var output, out var diagnostics);

        Assert.DoesNotContain(diagnostics, d => d.Id == "OPENAPI001");

        var json = output.SyntaxTrees
            .Select(t => t.ToString())
            .First(t => t.Contains("OpenApiOutput"));
        var start = json.IndexOf("@\"", StringComparison.Ordinal) + 2;
        var end = json.IndexOf("\", \"openapi.json\"", StringComparison.Ordinal);
        var doc = JsonDocument.Parse(json[start..end].Replace("\"\"", "\""));

        var paths = doc.RootElement.GetProperty("paths");
        Assert.True(paths.TryGetProperty("/items", out var item));
        var example = item.GetProperty("post").GetProperty("requestBody")
            .GetProperty("content").GetProperty("application/json").GetProperty("example");
        Assert.Equal("string", example.GetProperty("tags").GetProperty("key").GetString());
    }
}
