using Microsoft.CodeAnalysis;
using Microsoft.OpenApi.Any;
using Microsoft.OpenApi.Models;

namespace Oproto.Lambda.OpenApi.SourceGenerator;

public partial class OpenApiSpecGenerator
{
    private const string ExternalSchemasExtension = "x-external-schemas";

    /// <summary>
    ///     Names of the external schemas the specification references, in a stable order.
    /// </summary>
    private readonly SortedSet<string> _externalSchemas = new(StringComparer.Ordinal);

    /// <summary>
    ///     External types marked on the assembly, keyed by the type (the unbound definition for a generic type).
    /// </summary>
    private Dictionary<ISymbol, string?>? _assemblyExternalTypes;

    /// <summary>
    ///     Returns the reference to an external type, or null when the type is not external.
    /// </summary>
    private OpenApiSchema? TryCreateExternalSchema(ITypeSymbol typeSymbol)
    {
        if (typeSymbol is not INamedTypeSymbol namedType || !TryGetExternalName(namedType, out var name))
            return null;

        _externalSchemas.Add(name);

        return new OpenApiSchema
        {
            Reference = new OpenApiReference { Type = ReferenceType.Schema, Id = name }
        };
    }

    private bool TryGetExternalName(INamedTypeSymbol type, out string name)
    {
        name = string.Empty;

        string? explicitName;
        var definition = type.OriginalDefinition;

        var attribute = definition.GetAttributes()
            .FirstOrDefault(a => a.AttributeClass?.Name is "OpenApiExternalAttribute" or "OpenApiExternal");

        if (attribute != null)
        {
            explicitName = attribute.ConstructorArguments.Length > 0
                ? attribute.ConstructorArguments[0].Value as string
                : null;
            explicitName ??= attribute.NamedArguments
                .Where(n => n.Key == "Name")
                .Select(n => n.Value.Value as string)
                .FirstOrDefault();
        }
        else if (!GetAssemblyExternalTypes().TryGetValue(definition, out explicitName))
        {
            return false;
        }

        name = GetSchemaName(type, explicitName);
        return true;
    }

    private Dictionary<ISymbol, string?> GetAssemblyExternalTypes()
    {
        if (_assemblyExternalTypes != null)
            return _assemblyExternalTypes;

        _assemblyExternalTypes = new Dictionary<ISymbol, string?>(SymbolEqualityComparer.Default);

        if (_currentCompilation == null)
            return _assemblyExternalTypes;

        foreach (var attribute in _currentCompilation.Assembly.GetAttributes())
        {
            if (attribute.AttributeClass?.Name is not ("OpenApiExternalTypeAttribute" or "OpenApiExternalType"))
                continue;

            if (attribute.ConstructorArguments.Length == 0
                || attribute.ConstructorArguments[0].Value is not INamedTypeSymbol type)
                continue;

            var name = attribute.NamedArguments
                .Where(n => n.Key == "Name")
                .Select(n => n.Value.Value as string)
                .FirstOrDefault();

            _assemblyExternalTypes[type.OriginalDefinition] = name;
        }

        return _assemblyExternalTypes;
    }

    /// <summary>
    ///     Lists the external schemas in the document-level extension <c>x-external-schemas</c>.
    /// </summary>
    private void ApplyExternalSchemasExtension(OpenApiDocument document)
    {
        if (_externalSchemas.Count == 0)
            return;

        var names = new OpenApiArray();
        foreach (var name in _externalSchemas)
            names.Add(new OpenApiString(name));

        document.Extensions[ExternalSchemasExtension] = names;
    }
}
