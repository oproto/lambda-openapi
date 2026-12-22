using System.Reflection;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Diagnostics;
using Oproto.Lambda.OpenApi.SourceGenerator;

namespace DocsValidate.Harness;

/// <summary>
/// Runs the repository's real source generator over a compilation, and for snippets also the Lambda Annotations source
/// generator, so an example that a Lambda Annotations project would reject (for example AWSLambda0107 for a [FromRoute]
/// parameter that the route already binds) fails here too. New generator instances are used for every run.
/// </summary>
public static class GeneratorRunner
{
    public static readonly CSharpParseOptions ParseOptions = new(LanguageVersion.CSharp12);

    public sealed record Output(
        Compilation Compilation,
        IReadOnlyList<Diagnostic> GeneratorDiagnostics,
        IReadOnlyList<SyntaxTree> GeneratedTrees);

    public static CSharpCompilationOptions CompilationOptions() =>
        new(OutputKind.DynamicallyLinkedLibrary, nullableContextOptions: NullableContextOptions.Enable,
            allowUnsafe: true, concurrentBuild: false);

    static readonly Lazy<AnalyzerFileReference> LambdaAnnotations = new(() =>
    {
        var path = typeof(GeneratorRunner).Assembly.GetCustomAttributes<AssemblyMetadataAttribute>()
            .FirstOrDefault(a => a.Key == "LambdaAnnotationsGenerator")?.Value;
        if (string.IsNullOrEmpty(path) || !File.Exists(path))
            throw new DocsToolException($"Lambda Annotations source generator not found at '{path}'. Rebuild tools/docs-validate.");
        return new AnalyzerFileReference(path, new DirectoryAssemblyLoader());
    });

    /// <param name="withLambdaAnnotations">Also run the Lambda Annotations generator (snippets; not the fixtures).</param>
    public static Output Run(CSharpCompilation compilation, bool withLambdaAnnotations = false)
    {
        var generators = new List<ISourceGenerator> { new OpenApiSpecGenerator().AsSourceGenerator() };
        if (withLambdaAnnotations) generators.AddRange(LambdaAnnotations.Value.GetGenerators(LanguageNames.CSharp));
        var driver = CSharpGeneratorDriver.Create(generators, parseOptions: ParseOptions);
        driver = (CSharpGeneratorDriver)driver.RunGeneratorsAndUpdateCompilation(compilation, out var outCompilation, out var diagnostics);
        var input = new HashSet<SyntaxTree>(compilation.SyntaxTrees);
        var generated = outCompilation.SyntaxTrees.Where(t => !input.Contains(t)).ToList();
        return new Output(outCompilation, diagnostics, generated);
    }

    /// <summary>Loads analyzer assemblies and their dependencies from the analyzer's own folder.</summary>
    sealed class DirectoryAssemblyLoader : IAnalyzerAssemblyLoader
    {
        public void AddDependencyLocation(string fullPath) { }
        public Assembly LoadFromPath(string fullPath) => Assembly.LoadFrom(fullPath);
    }
}
