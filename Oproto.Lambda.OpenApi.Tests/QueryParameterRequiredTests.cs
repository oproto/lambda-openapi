#nullable enable
using System.Text.Json;
using Microsoft.CodeAnalysis.CSharp;
using Oproto.Lambda.OpenApi.SourceGenerator;

namespace Oproto.Lambda.OpenApi.Tests;

/// <summary>
/// Tests for GitHub issue #41: query parameters were never marked required.
/// </summary>
public class QueryParameterRequiredTests
{
    [Theory]
    [InlineData("[FromQuery] int limit", true)]
    [InlineData("[FromQuery] Guid companyId", true)]
    [InlineData("[FromQuery] int? limit", false)]
    [InlineData("[FromQuery] int limit = 10", false)]
    [InlineData("[FromQuery] string companyId", false)]
    [InlineData("[FromQuery] string? companyId = null", false)]
    [InlineData("[FromQuery, OpenApiSchema(Required = true)] string companyId", true)]
    [InlineData("[FromQuery, OpenApiSchema(Required = true)] int? limit", true)]
    [InlineData("[FromQuery, OpenApiSchema(Description = \"d\")] string companyId", false)]
    public void QueryParameter_RequiredFlag(string parameterDeclaration, bool expectedRequired)
    {
        var parameter = GetOnlyParameter(parameterDeclaration);

        Assert.Equal("query", parameter.GetProperty("in").GetString());
        var required = parameter.TryGetProperty("required", out var value) && value.GetBoolean();
        Assert.Equal(expectedRequired, required);
    }

    [Fact]
    public void PathParameter_StaysRequired()
    {
        var source = BuildSource("[FromRoute] string id", "/items/{id}");
        var doc = Generate(source);

        var parameter = doc.RootElement.GetProperty("paths").GetProperty("/items/{id}")
            .GetProperty("get").GetProperty("parameters")[0];
        Assert.Equal("path", parameter.GetProperty("in").GetString());
        Assert.True(parameter.GetProperty("required").GetBoolean());
    }

    private static JsonElement GetOnlyParameter(string parameterDeclaration)
    {
        var doc = Generate(BuildSource(parameterDeclaration, "/items"));
        var parameters = doc.RootElement.GetProperty("paths").GetProperty("/items")
            .GetProperty("get").GetProperty("parameters");
        Assert.Equal(1, parameters.GetArrayLength());
        return parameters[0];
    }

    private static string BuildSource(string parameterDeclaration, string route) => $@"
#nullable enable
using System;
using Amazon.Lambda.Annotations;
using Amazon.Lambda.Annotations.APIGateway;
using Oproto.Lambda.OpenApi.Attributes;

public class TestResponse {{ public int Id {{ get; set; }} }}

public class TestFunctions
{{
    [LambdaFunction]
    [RestApi(LambdaHttpMethod.Get, ""{route}"")]
    public TestResponse GetItems({parameterDeclaration}) => new TestResponse();
}}";

    private static JsonDocument Generate(string source)
    {
        var compilation = CompilerHelper.CreateCompilation(source);
        var driver = CSharpGeneratorDriver.Create(new OpenApiSpecGenerator());
        driver.RunGeneratorsAndUpdateCompilation(compilation, out var output, out var diagnostics);

        Assert.DoesNotContain(diagnostics, d => d.Id == "OPENAPI001");

        var generated = output.SyntaxTrees.Select(t => t.ToString()).First(t => t.Contains("OpenApiOutput"));
        var start = generated.IndexOf("@\"", StringComparison.Ordinal) + 2;
        var end = generated.IndexOf("\", \"openapi.json\"", StringComparison.Ordinal);
        return JsonDocument.Parse(generated[start..end].Replace("\"\"", "\""));
    }
}
