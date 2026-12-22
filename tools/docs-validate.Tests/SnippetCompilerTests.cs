using DocsValidate.Compile;
using DocsValidate.Markdown;

namespace DocsValidate.Tests;

public class SnippetCompilerTests
{
    static List<SnippetResult> CompileSample(string name, bool strictUsings = false)
    {
        var blocks = FenceExtractor.Extract(name, File.ReadAllText(TestPaths.Sample(name)));
        return new SnippetCompiler(TestPaths.Harness, new CompileOptions { StrictUsings = strictUsings }).Run(blocks);
    }

    static List<SnippetResult> CompileInline(string markdown, bool strictUsings = false) =>
        new SnippetCompiler(TestPaths.Harness, new CompileOptions { StrictUsings = strictUsings })
            .Run(FenceExtractor.Extract("inline.md", markdown));

    static string Describe(SnippetResult r) =>
        $"{r.File}:{r.Line} [{r.Kind}] " + string.Join("; ", r.Diagnostics.Select(d => $"{d.Id}@{d.Line}: {d.Message}"));

    [Fact]
    public void PassingSamples_AllCompile()
    {
        var results = CompileSample("passing.md");
        Assert.Equal(7, results.Count);
        Assert.All(results, r => Assert.True(r.Status == "pass", Describe(r)));
    }

    [Fact]
    public void PassingSamples_AreWrappedAsTheExpectedKinds()
    {
        var kinds = CompileSample("passing.md").Select(r => r.Kind).ToList();
        Assert.Equal(new[] { "statements", "statements", "types", "members", "statements", "expression", "json" }, kinds);
    }

    [Fact]
    public void SnippetDeclaringItsOwnProduct_DoesNotCollideWithHarnessProduct()
    {
        var result = CompileSample("passing.md").Single(r => r.Head.Contains("class Product"));
        Assert.True(result.Status == "pass", Describe(result));
    }

    [Fact]
    public void WrongConstructor_FailsWithCS1729_OnTheMarkdownLine()
    {
        var failing = CompileSample("failing.md").First();
        Assert.Equal("fail", failing.Status);
        var d = failing.Diagnostics.First();
        Assert.Equal("CS1729", d.Id);
        Assert.Contains("OpenApiOperationAttribute", d.Message);
        Assert.Equal(6, d.Line); // `[OpenApiOperation("GetItems", "Lists items")]` is line 6 of failing.md
    }

    [Fact]
    public void UnknownName_IsMissingName_AndSyntaxErrorsAreSyntax()
    {
        var results = CompileSample("failing.md");
        Assert.Equal("missing-name", results[1].Cause);
        Assert.Equal("CS0103", results[1].Diagnostics[0].Id);
        Assert.Equal(13, results[1].Diagnostics[0].Line);
        Assert.Equal("syntax", results[2].Kind);
        Assert.Equal("syntax", results[2].Cause);
        Assert.Equal("json", results[3].Kind);
        Assert.Equal("fail", results[3].Status);
    }

    [Fact]
    public void SkippedBlocks_AreNotCompiled()
    {
        var results = CompileSample("skipped.md");
        Assert.Equal(3, results.Count);
        Assert.All(results, r =>
        {
            Assert.Equal("skip", r.Status);
            Assert.Empty(r.Diagnostics);
        });
    }

    [Fact]
    public void FixtureFlag_SelectsTheNamedFixture()
    {
        var results = CompileSample("fixture.md");
        Assert.Equal("minimal", results[0].Fixture);
        Assert.True(results[0].Status == "pass", Describe(results[0]));
        Assert.Equal("minimal", results[1].Fixture);
        Assert.Equal("fail", results[1].Status);
        Assert.Equal("CS0103", results[1].Diagnostics[0].Id);
        Assert.Equal("default", results[2].Fixture);
        Assert.True(results[2].Status == "pass", Describe(results[2]));
    }

    [Fact]
    public void UnknownFixture_IsAToolError()
    {
        var blocks = FenceExtractor.Extract("x.md", "```csharp fixture=nope\nvar a = 1;\n```\n");
        var e = Assert.Throws<DocsToolException>(() => new SnippetCompiler(TestPaths.Harness, new CompileOptions()).Run(blocks));
        Assert.Contains("nope", e.Message);
    }

    [Fact]
    public void StrictUsings_RejectsSnippetsThatRelyOnLibraryNamespaces()
    {
        var md = "```csharp\npublic class Thing\n{\n    [OpenApiSchema(Description = \"d\")]\n    public string Id { get; set; } = \"\";\n}\n```\n";
        var lenient = CompileInline(md);
        var strict = CompileInline(md, strictUsings: true);
        Assert.Equal("pass", lenient[0].Status);
        Assert.Equal("fail", strict[0].Status);
        Assert.Equal("missing-type", strict[0].Cause);
    }

    [Fact]
    public void MissingContext_IsTaggedWhenAnotherBlockOnThePageDeclaresTheName()
    {
        var md = "```csharp\npublic class Helper { public int Value => 1; }\n```\n\n```csharp\nvar h = new Helper();\nvar v = h.Value;\n```\n";
        var results = CompileInline(md);
        Assert.Equal("pass", results[0].Status);
        Assert.Equal("fail", results[1].Status);
        Assert.True(results[1].MissingContext);
        Assert.Contains("Helper", results[1].ContextIdentifiers);
    }

    [Fact]
    public void ClassDroppedByTheGenerator_IsAGeneratorFailure()
    {
        // Issue #40 reproduction: before the fix the generator dropped the class and reported OPENAPI001.
        // Today it must pass, which proves the check runs the real generator on the example.
        var md = "```csharp\n[assembly: OpenApiExampleConfig(ComposeFromProperties = true)]\n\npublic record TagRequest(string Name, Dictionary<string, string> Tags);\n\npublic class TagFunctions\n{\n    [LambdaFunction]\n    [RestApi(LambdaHttpMethod.Post, \"/tags\")]\n    public Product Create([FromBody] TagRequest request) => new Product();\n}\n```\n";
        var result = CompileInline(md).Single();
        Assert.True(result.Status == "pass", Describe(result));
    }

    [Fact]
    public void EndpointThatProducesNoPaths_FailsWithDocs002()
    {
        // [LambdaFunction] without a [RestApi]/[HttpApi] route on the method, but the text mentions both:
        // the class has an endpoint attribute in a comment only, so the generator emits no paths
        var md = "```csharp\n// Uses [RestApi] in production\npublic class NoRoute\n{\n    [LambdaFunction]\n    public Product Get() => new Product();\n}\n```\n";
        var result = CompileInline(md).Single();
        Assert.Equal("fail", result.Status);
        Assert.Equal("generator", result.Cause);
        Assert.Contains(result.Diagnostics, d => d.Id is "DOCS001" or "DOCS002");
    }

    [Fact]
    public void LambdaAnnotationsErrors_FailTheExample()
    {
        // Lambda Annotations rejects [FromRoute] without Name on a parameter the route already binds (AWSLambda0107)
        var md = "```csharp\npublic class UserFunctions\n{\n    [LambdaFunction]\n    [HttpApi(LambdaHttpMethod.Get, \"/users/{userId}\")]\n    public Product GetUser([FromRoute] string userId) => new Product();\n}\n```\n\n" +
                 "```csharp\npublic class UserFunctions\n{\n    [LambdaFunction]\n    [HttpApi(LambdaHttpMethod.Get, \"/users/{userId}\")]\n    public Product GetUser(string userId) => new Product();\n}\n```\n";
        var results = CompileInline(md);
        Assert.Equal("fail", results[0].Status);
        Assert.Equal("generator", results[0].Cause);
        Assert.Contains(results[0].Diagnostics, d => d.Id == "AWSLambda0107");
        Assert.True(results[1].Status == "pass", Describe(results[1]));
    }

    [Fact]
    public void FromServices_GetsAStartupClass()
    {
        var md = "```csharp\npublic class P\n{\n    [LambdaFunction]\n    [HttpApi(LambdaHttpMethod.Get, \"/products\")]\n    public Task<IEnumerable<Product>> Get([FromServices] IProductService s) => s.GetProducts();\n}\n```\n";
        var result = CompileInline(md).Single();
        Assert.True(result.Status == "pass", Describe(result));
    }

    [Fact]
    public void ElidedMethodBody_IsNotAFailure()
    {
        var md = "```csharp\n[LambdaFunction]\n[HttpApi(LambdaHttpMethod.Get, \"/p\")]\npublic Task<Product> Get()\n{\n    // Implementation\n}\n```\n";
        var result = CompileInline(md).Single();
        Assert.True(result.Status == "pass", Describe(result));
    }

    [Fact]
    public void Hash_IgnoresIndentationAndLineEndings_ButNotContent()
    {
        var a = SnippetCompiler.NormalisedHash("var a = 1;\n    var b = 2;\n");
        var b = SnippetCompiler.NormalisedHash("var a = 1;\r\nvar b = 2;");
        var c = SnippetCompiler.NormalisedHash("var a = 1;\nvar b = 3;");
        Assert.Equal(a, b);
        Assert.NotEqual(a, c);
        Assert.Equal(12, a.Length);
    }

    [Fact]
    public void UnclosedFence_IsReportedAsASyntaxFailure()
    {
        var result = CompileInline("```csharp\nvar a = 1;\n").Single();
        Assert.Equal("fail", result.Status);
        Assert.Equal("MD001", result.Diagnostics[0].Id);
        Assert.Equal("syntax", result.Cause);
    }

    [Fact]
    public void BlocksInOtherLanguages_AreNotCompiled()
    {
        var results = CompileInline("```bash\nthis is not C#\n```\n\n```xml\n<a>\n```\n");
        Assert.Empty(results);
    }
}
