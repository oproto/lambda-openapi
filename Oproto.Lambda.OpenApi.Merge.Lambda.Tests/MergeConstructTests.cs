using Amazon.CDK;
using Amazon.CDK.Assertions;
using Amazon.CDK.AWS.S3;
using Oproto.Lambda.OpenApi.Merge.Cdk;

namespace Oproto.Lambda.OpenApi.Merge.Lambda.Tests;

/// <summary>
/// Tests for how OpenApiMergeConstruct finds and configures the merge Lambda.
/// </summary>
public class MergeConstructTests : IDisposable
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), "merge-construct-" + Guid.NewGuid().ToString("N"));
    private readonly string _lambdaDir;

    public MergeConstructTests()
    {
        _lambdaDir = Path.Combine(_root, "lambda");
        Directory.CreateDirectory(_lambdaDir);
        File.WriteAllText(Path.Combine(_lambdaDir, "placeholder.txt"), "x");
    }

    public void Dispose() => Directory.Delete(_root, true);

    private static OpenApiMergeConstructProps Props(IBucket bucket, string? lambdaCodePath) => new()
    {
        InputBucket = bucket,
        ApiPrefixes = new[] { "publicapi/" },
        LambdaCodePath = lambdaCodePath
    };

    [Fact]
    public void LambdaCodePath_IsUsed_AndFunctionRunsOnDotnet10()
    {
        var app = new App(new AppProps { Outdir = Path.Combine(_root, "cdk.out") });
        var stack = new Stack(app, "TestStack");
        var bucket = new Bucket(stack, "Bucket");

        _ = new OpenApiMergeConstruct(stack, "Merge", Props(bucket, _lambdaDir));

        var template = Template.FromStack(stack);
        template.HasResourceProperties("AWS::Lambda::Function", new Dictionary<string, object>
        {
            ["Runtime"] = "dotnet10"
        });
    }

    [Fact]
    public void Handler_PointsAtTheGeneratedEntryPointInTheLambdaAssembly()
    {
        var app = new App(new AppProps { Outdir = Path.Combine(_root, "cdk.out") });
        var stack = new Stack(app, "TestStack");
        var bucket = new Bucket(stack, "Bucket");

        _ = new OpenApiMergeConstruct(stack, "Merge", Props(bucket, _lambdaDir));

        var functions = Template.FromStack(stack).FindResources("AWS::Lambda::Function");
        var handler = functions.Values
            .Select(f => ((System.Text.Json.JsonElement)System.Text.Json.JsonSerializer.SerializeToElement(f)))
            .Select(f => f.GetProperty("Properties").GetProperty("Handler").GetString())
            .Single(h => h!.StartsWith("Oproto.Lambda.OpenApi.Merge.Lambda::"))!;

        // Lambda rejects handler strings longer than 128 characters
        Assert.True(handler.Length <= 128, $"Handler is {handler.Length} characters");

        var parts = handler.Split("::");
        Assert.Equal(3, parts.Length);
        var assembly = typeof(Oproto.Lambda.OpenApi.Merge.Lambda.Functions.MergeFunction).Assembly;
        Assert.Equal(parts[0], assembly.GetName().Name);
        var type = assembly.GetType(parts[1]);
        Assert.NotNull(type);
        Assert.NotNull(type!.GetMethod(parts[2]));
    }

    [Fact]
    public void MissingLambdaCodePath_ThrowsWithGuidance()
    {
        var app = new App();
        var stack = new Stack(app, "TestStack");
        var bucket = new Bucket(stack, "Bucket");

        var ex = Assert.Throws<DirectoryNotFoundException>(() =>
            new OpenApiMergeConstruct(stack, "Merge", Props(bucket, Path.Combine(_lambdaDir, "missing"))));

        Assert.Contains("LambdaCodePath", ex.Message);
    }

    [Fact]
    public void NoBundledLambda_ThrowsWithGuidance()
    {
        // The test host does not import the package's build props, so nothing is bundled here.
        var app = new App();
        var stack = new Stack(app, "TestStack");
        var bucket = new Bucket(stack, "Bucket");

        var ex = Assert.Throws<DirectoryNotFoundException>(() =>
            new OpenApiMergeConstruct(stack, "Merge", Props(bucket, null)));

        Assert.Contains("prebuilt merge Lambda was not found", ex.Message);
    }
}
