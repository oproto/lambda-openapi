using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using Microsoft.Build.Framework;
using Microsoft.Build.Utilities;

namespace Oproto.Lambda.OpenApi.Build;

public class ExtractOpenApiSpecTask : Task
{
    [Required] public string AssemblyPath { get; set; }

    [Required] public string OutputPath { get; set; }

    /// <summary>
    /// Optional path to the intermediate output directory where generated files are stored.
    /// Used for AOT-compatible extraction from source files.
    /// </summary>
    public string IntermediateOutputPath { get; set; }

    /// <summary>
    /// Optional path set by CompilerGeneratedFilesOutputPath MSBuild property.
    /// When EmitCompilerGeneratedFiles=true, this is where generated files are written.
    /// </summary>
    public string CompilerGeneratedFilesOutputPath { get; set; }

    public override bool Execute()
    {
        try
        {
            Log.LogMessage(MessageImportance.High, $"Loading assembly from: {AssemblyPath}");

            // Validate assembly path exists
            if (!File.Exists(AssemblyPath))
            {
                Log.LogError($"Assembly not found: {AssemblyPath}");
                return false;
            }

            // Validate OutputPath
            if (string.IsNullOrEmpty(Path.GetExtension(OutputPath)))
                OutputPath = Path.Combine(OutputPath, "openapi.json");

            // Strategy 1: Try parsing generated source file (AOT-compatible)
            var json = TryExtractFromSourceFile();

            // Strategy 2: Fall back to reflection (non-AOT)
            if (json == null)
            {
                json = TryExtractViaReflection();
            }

            if (json == null)
            {
                Log.LogWarning($"No OpenAPI specification found in {AssemblyPath}. " +
                    "Check that the project has [LambdaFunction] methods " +
                    "with [RestApi] or [HttpApi] and references the Oproto.Lambda.OpenApi source generator. " +
                    "Build with -v:n to see the extraction messages.");
                return true;
            }

            // Ensure directory exists
            var directory = Path.GetDirectoryName(OutputPath);
            if (!string.IsNullOrEmpty(directory)) Directory.CreateDirectory(directory);

            // Write the spec to file
            File.WriteAllText(OutputPath, json);

            Log.LogMessage(MessageImportance.Normal,
                $"Successfully wrote OpenAPI specification to: {OutputPath}");

            return true;
        }
        catch (Exception ex)
        {
            Log.LogError($"Failed to extract or write OpenAPI specification: {ex.Message}");
            Log.LogMessage(MessageImportance.High, $"Stack trace: {ex.StackTrace}");
            return false;
        }
    }

    /// <summary>
    /// Attempts to extract the OpenAPI JSON from the generated source file.
    /// This method is AOT-compatible as it doesn't require loading the assembly.
    /// </summary>
    private string TryExtractFromSourceFile()
    {
        var sourceFilePath = FindGeneratedSourceFile();
        if (sourceFilePath == null || !File.Exists(sourceFilePath))
        {
            Log.LogMessage(MessageImportance.Low,
                "Generated source file not found. Will try reflection fallback.");
            return null;
        }

        Log.LogMessage(MessageImportance.Normal,
            $"Found generated source file: {sourceFilePath}");

        return ExtractJsonFromSourceFile(sourceFilePath);
    }

    /// <summary>
    /// Finds the generated OpenApiOutput.g.cs file in the intermediate output directory.
    /// </summary>
    private string FindGeneratedSourceFile()
    {
        // If CompilerGeneratedFilesOutputPath is set, check there first
        if (!string.IsNullOrEmpty(CompilerGeneratedFilesOutputPath))
        {
            var customPaths = new[]
            {
                Path.Combine(CompilerGeneratedFilesOutputPath,
                    "Oproto.Lambda.OpenApi.SourceGenerator",
                    "Oproto.Lambda.OpenApi.SourceGenerator.OpenApiSpecGenerator",
                    "OpenApiOutput.g.cs"),
                Path.Combine(CompilerGeneratedFilesOutputPath,
                    "Oproto.Lambda.OpenApi.SourceGenerator",
                    "OpenApiSpecGenerator",
                    "OpenApiOutput.g.cs"),
            };

            foreach (var path in customPaths)
            {
                Log.LogMessage(MessageImportance.Low, $"Looking for generated file at: {path}");
                if (File.Exists(path))
                {
                    return path;
                }
            }
        }

        // Build possible paths to the generated file
        var possiblePaths = new[]
        {
            // Standard path when EmitCompilerGeneratedFiles=true
            GetGeneratedFilePath("Oproto.Lambda.OpenApi.SourceGenerator",
                "Oproto.Lambda.OpenApi.SourceGenerator.OpenApiSpecGenerator",
                "OpenApiOutput.g.cs"),
            // Alternative path structure
            GetGeneratedFilePath("Oproto.Lambda.OpenApi.SourceGenerator",
                "OpenApiSpecGenerator",
                "OpenApiOutput.g.cs"),
        };

        foreach (var path in possiblePaths)
        {
            if (path != null && File.Exists(path))
            {
                return path;
            }
        }

        return null;
    }

    private string GetGeneratedFilePath(string generatorName, string generatorTypeName, string fileName)
    {
        string objDir;

        if (!string.IsNullOrEmpty(IntermediateOutputPath))
        {
            // IntermediateOutputPath is typically obj/Debug/net8.0/ - go up to obj/
            var intermediateDir = IntermediateOutputPath.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            objDir = Path.GetDirectoryName(Path.GetDirectoryName(intermediateDir));
            if (objDir == null)
            {
                // Fallback: just use obj relative to IntermediateOutputPath parent
                objDir = Path.Combine(Path.GetDirectoryName(Path.GetDirectoryName(Path.GetDirectoryName(intermediateDir))) ?? "", "obj");
            }
        }
        else
        {
            // Try to infer from AssemblyPath (bin/Debug/net8.0/assembly.dll)
            var assemblyDir = Path.GetDirectoryName(AssemblyPath);
            if (assemblyDir == null) return null;

            // Go up from bin/Debug/net8.0 to project root, then into obj
            var projectDir = Path.GetDirectoryName(Path.GetDirectoryName(Path.GetDirectoryName(assemblyDir)));
            if (projectDir == null) return null;

            objDir = Path.Combine(projectDir, "obj");
        }

        // Generated files can be in obj/Generated/ or obj/GeneratedFiles/ depending on SDK version
        var pathGenerated = Path.Combine(objDir, "Generated", generatorName, generatorTypeName, fileName);
        var pathGeneratedFiles = Path.Combine(objDir, "GeneratedFiles", generatorName, generatorTypeName, fileName);

        Log.LogMessage(MessageImportance.Low, $"Looking for generated file at: {pathGenerated}");
        Log.LogMessage(MessageImportance.Low, $"Looking for generated file at: {pathGeneratedFiles}");

        // Return whichever exists
        if (File.Exists(pathGenerated)) return pathGenerated;
        var path = pathGeneratedFiles;
        Log.LogMessage(MessageImportance.Low, $"Looking for generated file at: {path}");
        return path;
    }

    /// <summary>
    /// Extracts the JSON string from the generated source file content.
    /// The file contains: [assembly: OpenApiOutput(@"...", "openapi.json")]
    /// </summary>
    private string ExtractJsonFromSourceFile(string filePath)
    {
        try
        {
            var content = File.ReadAllText(filePath);

            // Match the OpenApiOutput attribute with verbatim string
            // In verbatim strings, quotes are escaped as "" so we need to match that pattern
            // Pattern: [assembly: OpenApiOutput(@"...", "...")]
            // The verbatim string content can contain "" (escaped quotes) so we match either
            // non-quote characters or pairs of quotes
            var match = Regex.Match(content,
                @"\[assembly:\s*OpenApiOutput\s*\(\s*@""((?:[^""]|"""")*)""\s*,",
                RegexOptions.Singleline);

            if (match.Success)
            {
                // Unescape the verbatim string (double quotes become single quotes)
                var json = match.Groups[1].Value.Replace("\"\"", "\"");
                Log.LogMessage(MessageImportance.Low,
                    "Successfully extracted JSON from generated source file.");
                return json;
            }

            Log.LogMessage(MessageImportance.Low,
                "Could not parse OpenApiOutput attribute from generated source file.");
            return null;
        }
        catch (Exception ex)
        {
            Log.LogMessage(MessageImportance.Low,
                $"Error reading generated source file: {ex.Message}");
            return null;
        }
    }

    /// <summary>
    /// Attempts to extract the OpenAPI JSON via reflection.
    /// This is the fallback method for non-AOT scenarios.
    /// Uses MetadataLoadContext to read metadata without loading dependencies.
    /// </summary>
    private string TryExtractViaReflection()
    {
        // Read the attribute from the metadata tables first: it needs none of the assembly's dependencies (#52)
        try
        {
            var fromMetadata = OpenApiOutputAttributeReader.Read(AssemblyPath);
            if (fromMetadata != null)
            {
                Log.LogMessage(MessageImportance.High, "Successfully extracted JSON from assembly metadata.");
                return fromMetadata;
            }

            Log.LogMessage(MessageImportance.High, "No OpenApiOutput attribute found in assembly metadata.");
            return null;
        }
        catch (Exception ex)
        {
            Log.LogMessage(MessageImportance.High,
                $"Reading assembly metadata failed, trying MetadataLoadContext: {ex.Message}");
        }

        try
        {
            var assemblyDir = Path.GetDirectoryName(AssemblyPath);
            Log.LogMessage(MessageImportance.High, $"Trying reflection extraction from: {assemblyDir}");

            // Collect assemblies for the resolver, avoiding duplicates that cause
            // "assembly has already been loaded" errors in MetadataLoadContext.
            // This can happen when:
            // 1. Same assembly exists in multiple directories (output + runtime)
            // 2. Different SDK version (e.g., .NET 10) builds a different target (e.g., .NET 8)
            var assemblyPathsByName = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            
            // Add the target assembly first
            assemblyPathsByName[Path.GetFileName(AssemblyPath)] = AssemblyPath;
            
            // Add assemblies from output directory - these should match the target framework
            if (assemblyDir != null)
            {
                foreach (var dll in Directory.GetFiles(assemblyDir, "*.dll"))
                {
                    var fileName = Path.GetFileName(dll);
                    if (!assemblyPathsByName.ContainsKey(fileName))
                    {
                        assemblyPathsByName[fileName] = dll;
                    }
                }
            }

            // Try to find the target framework's reference assemblies from the SDK packs
            // This is more reliable than using the running runtime when SDK version differs from target
            var referenceAssembliesAdded = TryAddReferenceAssemblies(assemblyPathsByName);
            
            // Only fall back to running runtime assemblies if we couldn't find reference assemblies
            // and the output directory doesn't have core assemblies (e.g., System.Private.CoreLib)
            if (!referenceAssembliesAdded && !assemblyPathsByName.ContainsKey("System.Private.CoreLib.dll"))
            {
                var coreAssemblyPath = typeof(object).Assembly.Location;
                var coreDir = Path.GetDirectoryName(coreAssemblyPath);
                if (coreDir != null)
                {
                    Log.LogMessage(MessageImportance.Low, 
                        $"Adding runtime assemblies from: {coreDir}");
                    foreach (var dll in Directory.GetFiles(coreDir, "*.dll"))
                    {
                        var fileName = Path.GetFileName(dll);
                        if (!assemblyPathsByName.ContainsKey(fileName))
                        {
                            assemblyPathsByName[fileName] = dll;
                        }
                    }
                }
            }

            var resolver = new PathAssemblyResolver(assemblyPathsByName.Values);
            using var mlc = new MetadataLoadContext(resolver);

            var assembly = mlc.LoadFromAssemblyPath(AssemblyPath);

            // Find the OpenApiOutput attribute
            var attributeData = assembly.CustomAttributes
                .FirstOrDefault(a => a.AttributeType.FullName == "Oproto.Lambda.OpenApi.Attributes.OpenApiOutputAttribute");

            if (attributeData == null)
            {
                Log.LogMessage(MessageImportance.High,
                    "No OpenApiOutput attribute found in assembly via MetadataLoadContext.");
                return null;
            }

            // Get the first constructor argument (the JSON specification)
            if (attributeData.ConstructorArguments.Count > 0)
            {
                var json = attributeData.ConstructorArguments[0].Value as string;
                Log.LogMessage(MessageImportance.High,
                    "Successfully extracted JSON via MetadataLoadContext.");
                return json;
            }

            Log.LogMessage(MessageImportance.High,
                "OpenApiOutput attribute found but no constructor arguments.");
            return null;
        }
        catch (Exception ex)
        {
            Log.LogMessage(MessageImportance.High,
                $"Reflection extraction failed: {ex.Message}");
            Log.LogMessage(MessageImportance.High,
                $"Stack trace: {ex.StackTrace}");
            return null;
        }
    }

    /// <summary>
    /// Attempts to add reference assemblies from the .NET SDK packs directory.
    /// This ensures we use assemblies matching the target framework, not the running SDK.
    /// </summary>
    private bool TryAddReferenceAssemblies(Dictionary<string, string> assemblyPathsByName)
    {
        try
        {
            // Try to determine target framework from the assembly path (e.g., bin/Debug/net8.0/)
            var assemblyDir = Path.GetDirectoryName(AssemblyPath);
            if (assemblyDir == null) return false;

            var tfmDir = Path.GetFileName(assemblyDir); // e.g., "net8.0"
            if (string.IsNullOrEmpty(tfmDir) || !tfmDir.StartsWith("net")) return false;

            // Look for reference assemblies in the SDK packs directory
            // Typical path: ~/.dotnet/packs/Microsoft.NETCore.App.Ref/{version}/ref/{tfm}/
            var dotnetRoot = Environment.GetEnvironmentVariable("DOTNET_ROOT");
            if (string.IsNullOrEmpty(dotnetRoot))
            {
                // Try common locations
                var home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
                var possibleRoots = new[]
                {
                    Path.Combine(home, ".dotnet"),
                    "/usr/share/dotnet",
                    "/usr/local/share/dotnet",
                    @"C:\Program Files\dotnet"
                };
                dotnetRoot = possibleRoots.FirstOrDefault(Directory.Exists);
            }

            if (string.IsNullOrEmpty(dotnetRoot) || !Directory.Exists(dotnetRoot)) return false;

            var packsDir = Path.Combine(dotnetRoot, "packs", "Microsoft.NETCore.App.Ref");
            if (!Directory.Exists(packsDir)) return false;

            // Find the appropriate version directory
            var versionDirs = Directory.GetDirectories(packsDir)
                .Select(d => new { Path = d, Name = Path.GetFileName(d) })
                .Where(d => d.Name.StartsWith(tfmDir.Replace("net", ""))) // e.g., "8.0" for "net8.0"
                .OrderByDescending(d => d.Name)
                .ToList();

            foreach (var versionDir in versionDirs)
            {
                var refDir = Path.Combine(versionDir.Path, "ref", tfmDir);
                if (Directory.Exists(refDir))
                {
                    Log.LogMessage(MessageImportance.Low, 
                        $"Adding reference assemblies from: {refDir}");
                    foreach (var dll in Directory.GetFiles(refDir, "*.dll"))
                    {
                        var fileName = Path.GetFileName(dll);
                        if (!assemblyPathsByName.ContainsKey(fileName))
                        {
                            assemblyPathsByName[fileName] = dll;
                        }
                    }
                    return true;
                }
            }

            return false;
        }
        catch (Exception ex)
        {
            Log.LogMessage(MessageImportance.Low, 
                $"Could not locate reference assemblies: {ex.Message}");
            return false;
        }
    }
}
