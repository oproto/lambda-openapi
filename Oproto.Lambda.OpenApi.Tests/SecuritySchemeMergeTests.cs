#nullable enable
using System.Text.Json;
using Microsoft.CodeAnalysis.CSharp;
using Oproto.Lambda.OpenApi.SourceGenerator;

namespace Oproto.Lambda.OpenApi.Tests;

/// <summary>
/// Security schemes must survive the merge of the per-class documents. Found by the lambdaopenapi.dev snippets:
/// a project with two or more function classes generated no components.securitySchemes.
/// </summary>
public class SecuritySchemeMergeTests
{
    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    public void SecuritySchemes_AreKept_ForAnyNumberOfFunctionClasses(int classCount)
    {
        var classes = string.Join("\n", Enumerable.Range(1, classCount).Select(i => $@"
public class Functions{i}
{{
    [LambdaFunction]
    [HttpApi(LambdaHttpMethod.Get, ""/items{i}"")]
    public string Get{i}() => ""x"";
}}"));
        var source = $@"
using Amazon.Lambda.Annotations;
using Amazon.Lambda.Annotations.APIGateway;
using Oproto.Lambda.OpenApi.Attributes;

[assembly: OpenApiSecurityScheme(""apiKey"",
    Type = OpenApiSecuritySchemeType.ApiKey,
    ApiKeyName = ""x-api-key"",
    ApiKeyLocation = ApiKeyLocation.Header)]
[assembly: OpenApiSecurityScheme(""oauth2"",
    Type = OpenApiSecuritySchemeType.OAuth2,
    AuthorizationUrl = ""https://auth.example.com/authorize"",
    TokenUrl = ""https://auth.example.com/token"",
    Scopes = ""read:Read access"")]
{classes}";

        var doc = Generate(source);

        Assert.Equal(classCount, doc.RootElement.GetProperty("paths").EnumerateObject().Count());
        var schemes = doc.RootElement.GetProperty("components").GetProperty("securitySchemes");
        Assert.Equal(new[] { "apiKey", "oauth2" }, schemes.EnumerateObject().Select(p => p.Name).ToArray());
    }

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
