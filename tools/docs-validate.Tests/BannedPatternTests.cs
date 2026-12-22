using DocsValidate.Banned;
using DocsValidate.Cli;
using DocsValidate.Markdown;
namespace DocsValidate.Tests;
public sealed class BannedPatternTests : IDisposable
{
    static readonly string RepoRoot = FindRoot();
    static readonly List<BannedRule> Rules = BannedPatternCheck.LoadRules(BannedPatternCheck.DefaultRulesPath(RepoRoot));
    readonly string _dir = Directory.CreateTempSubdirectory("docs-validate-banned").FullName;
    public void Dispose() => Directory.Delete(_dir, true);
    static string FindRoot()
    {
        for (var d = new DirectoryInfo(AppContext.BaseDirectory); d != null; d = d.Parent)
            if (File.Exists(Path.Combine(d.FullName, "Oproto.Lambda.OpenApi.sln"))) return d.FullName;
        throw new InvalidOperationException("repository root not found");
    }
    static List<BannedHit> Scan(string code, string lang = "csharp", string fenceFlags = "", string file = "docs/x.md") =>
        BannedPatternCheck.Scan(FenceExtractor.Extract(file, $"```{lang} {fenceFlags}\n{code}\n```\n"), Rules);
    static string[] RuleIds(List<BannedHit> hits) => hits.Select(h => h.RuleId).Distinct().OrderBy(x => x, StringComparer.Ordinal).ToArray();
    [Theory]
    [InlineData("using Oproto.OpenApi;")]
    [InlineData("using Oproto.OpenApi.Attributes;")]
    [InlineData("[Oproto.OpenApi.OpenApiTag(\"Users\")]\npublic class F { }")]
    public void OldPackageNamespace_IsFlagged(string code) =>
        Assert.Equal(new[] { "old-package-namespace" }, RuleIds(Scan(code)));

    [Theory]
    [InlineData("using Oproto.Lambda.OpenApi;")]
    [InlineData("using Oproto.Lambda.OpenApi.Attributes;")]
    [InlineData("var x = typeof(Oproto.Lambda.OpenApi.Attributes.OpenApiTagAttribute);")]
    public void CurrentNamespace_IsNotFlagged(string code) => Assert.Empty(Scan(code));

    const string BadLine = "using Oproto.OpenApi;";

    [Fact]
    public void LineWithCrossMark_IsExempt()
    {
        var code = "// \u274C WRONG\n" + BadLine + " // \u274C old name\n" + BadLine;
        var hit = Assert.Single(Scan(code));
        Assert.Equal(4, hit.Line);
    }

    [Fact]
    public void SkipFence_IsExempt()
    {
        Assert.Empty(Scan(BadLine, fenceFlags: "skip"));
        var withComment = BannedPatternCheck.Scan(FenceExtractor.Extract("docs/x.md", "<!-- docs-test: skip -->\n```csharp\n" + BadLine + "\n```\n"), Rules);
        Assert.Empty(withComment);
    }

    [Fact]
    public void DocumentationChangelog_IsExempt() =>
        Assert.Empty(Scan(BadLine, file: "docs/DOCUMENTATION_CHANGELOG.md"));

    [Fact]
    public void ProseOutsideFences_IsNotScanned()
    {
        var blocks = FenceExtractor.Extract("docs/x.md", "The package used to be called `Oproto.OpenApi`.\n\n```csharp\nvar a = 1;\n```\n");
        Assert.Empty(BannedPatternCheck.Scan(blocks, Rules));
    }

    [Fact]
    public void HitLine_IsTheMarkdownLine()
    {
        var blocks = FenceExtractor.Extract("docs/x.md", "# T\n\ntext\n\n```csharp\nvar a = 1;\n" + BadLine + "\n```\n");
        var hit = Assert.Single(BannedPatternCheck.Scan(blocks, Rules));
        Assert.Equal(7, hit.Line);
        Assert.Equal(BadLine, hit.MatchedLine);
    }

    [Fact]
    public void Key_DoesNotDependOnLineNumber()
    {
        var a = Scan(BadLine).Single();
        var blocks = FenceExtractor.Extract("docs/x.md", "# A new heading\n\n\n```csharp\n\n" + BadLine + "\n```\n");
        var b = Assert.Single(BannedPatternCheck.Scan(blocks, Rules));
        Assert.NotEqual(a.Line, b.Line);
        Assert.Equal(a.Key, b.Key);
    }

    [Fact]
    public void ReferenceSteeringDocument_HasNoHits()
    {
        var path = Path.Combine(RepoRoot, ".kiro", "steering", "oproto-lambda-openapi.md");
        var blocks = FenceExtractor.ExtractFiles(RepoRoot, new[] { path });
        Assert.NotEmpty(blocks);
        Assert.Empty(BannedPatternCheck.Scan(blocks, Rules));
    }

    [Fact]
    public void EveryRule_HasEvidenceAndAUsableRegex()
    {
        Assert.NotEmpty(Rules);
        foreach (var r in Rules)
        {
            Assert.False(string.IsNullOrWhiteSpace(r.Evidence), r.Id);
            Assert.False(string.IsNullOrWhiteSpace(r.Replacement), r.Id);
            Assert.False(string.IsNullOrWhiteSpace(r.Description), r.Id);
        }
        Assert.Contains(Rules, r => r.Id == "old-package-namespace");
    }

    // ---- command and ratchet ----
    string Write(string name, string content)
    {
        var full = Path.Combine(_dir, name);
        Directory.CreateDirectory(Path.GetDirectoryName(full)!);
        File.WriteAllText(full, content);
        return full;
    }
    BannedRequest Request(IEnumerable<string> files, bool update = false) => new()
    {
        Root = _dir,
        Paths = files.Select(f => Path.Combine(_dir, f)).ToList(),
        RulesPath = BannedPatternCheck.DefaultRulesPath(RepoRoot),
        AllowlistPath = Path.Combine(_dir, "banned-allow.json"),
        ResultsPath = Path.Combine(_dir, "banned-results.json"),
        UpdateAllowlist = update,
    };
    (int Exit, string Output) Run(BannedRequest req)
    {
        var output = new StringWriter();
        return (BannedCommand.Run(req, output), output.ToString());
    }
    const string Bad = "```csharp\nusing Oproto.OpenApi;\n```\n";
    [Fact]
    public void Command_ListsHitsPerRule_AndFailsWithAnEmptyAllowlist()
    {
        Write("a.md", "# A\n\n" + Bad);
        var (exit, output) = Run(Request(new[] { "a.md" }));
        Assert.Equal(1, exit);
        Assert.Contains("old-package-namespace: 1 hit(s)", output);
        Assert.Contains("NEW a.md:4", output);
    }
    [Fact]
    public void Command_KnownHitPasses_NewHitFails_FixedHitIsStale()
    {
        Write("a.md", Bad);
        Assert.Equal(0, Run(Request(new[] { "a.md" }, update: true)).Exit);
        Assert.Equal(0, Run(Request(new[] { "a.md" })).Exit);
        Write("a.md", "intro\n\n" + Bad + "\n```csharp\nusing Oproto.OpenApi.Attributes;\n```\n");
        var (exit, output) = Run(Request(new[] { "a.md" }));
        Assert.Equal(1, exit);
        Assert.Contains("old-package-namespace", output);
        Write("a.md", "```csharp\nusing Oproto.Lambda.OpenApi;\n```\n");
        var (exit2, output2) = Run(Request(new[] { "a.md" }));
        Assert.Equal(0, exit2);
        Assert.Contains("1 stale", output2);
    }
    [Fact]
    public void Command_HitsInTheReferenceDocument_AreNeverAllowlisted()
    {
        var rel = Path.Combine(".kiro", "steering", "oproto-lambda-openapi.md");
        Write(rel, Bad);
        Assert.Equal(1, Run(Request(new[] { rel }, update: true)).Exit);
        Assert.False(File.Exists(Path.Combine(_dir, "banned-allow.json")));
        Assert.Equal(1, Run(Request(new[] { rel })).Exit);
    }
}
