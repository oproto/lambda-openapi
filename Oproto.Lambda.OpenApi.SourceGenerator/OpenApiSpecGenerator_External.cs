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

        // A schema set defines the type in this document, so the reference is not an external one
        if (!_schemaSetTypes.Contains(namedType.OriginalDefinition))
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

    /// <summary>
    ///     Types that the schema set of this project defines.
    /// </summary>
    private readonly HashSet<ISymbol> _schemaSetTypes = new(SymbolEqualityComparer.Default);

    private static bool HasSchemaSet(Compilation? compilation) =>
        compilation != null
        && compilation.Assembly.GetAttributes()
            .Any(a => a.AttributeClass?.Name is "OpenApiSchemaSetAttribute" or "OpenApiSchemaSet");

    /// <summary>
    ///     Adds the definition of every external type the project can see to the document and takes the names out of
    ///     <c>x-external-schemas</c>, because this document is their owner.
    /// </summary>
    private void AddSchemaSet(OpenApiDocument document, Compilation compilation)
    {
        _currentCompilation = compilation;

        var types = FindSchemaSetTypes(compilation);
        foreach (var type in types)
            _schemaSetTypes.Add(type);

        document.Components ??= new OpenApiComponents();
        document.Components.Schemas ??= new Dictionary<string, OpenApiSchema>();

        foreach (var type in types)
        {
            if (!TryGetExternalName(type, out var name))
                continue;

            document.Components.Schemas[name] = IsSimpleType(type)
                ? CreateSimpleTypeSchema(type)
                : CreateComplexTypeSchema(type);
        }

        // Types that the definitions use are added to the shared components as the schemas are built
        foreach (var schema in _components.Schemas)
        {
            if (!document.Components.Schemas.ContainsKey(schema.Key))
                document.Components.Schemas[schema.Key] = schema.Value;
        }

        // The references that point to a type defined here are not external for this document
        var remaining = _externalSchemas
            .Where(n => !document.Components.Schemas.ContainsKey(n))
            .ToList();
        _externalSchemas.Clear();
        foreach (var name in remaining)
            _externalSchemas.Add(name);

        document.Extensions.Remove(ExternalSchemasExtension);
        ApplyExternalSchemasExtension(document);

        SortDocument(document);
    }

    private List<INamedTypeSymbol> FindSchemaSetTypes(Compilation compilation)
    {
        var found = new Dictionary<string, INamedTypeSymbol>(StringComparer.Ordinal);

        void Add(INamedTypeSymbol type)
        {
            if (!type.IsGenericType)
                found[type.ToDisplayString()] = type;
        }

        void Visit(INamespaceSymbol ns, bool publicOnly)
        {
            foreach (var member in ns.GetMembers())
            {
                if (member is INamespaceSymbol child)
                {
                    Visit(child, publicOnly);
                }
                else if (member is INamedTypeSymbol type
                         && (!publicOnly || type.DeclaredAccessibility == Accessibility.Public)
                         && type.GetAttributes().Any(a => a.AttributeClass?.Name is "OpenApiExternalAttribute" or "OpenApiExternal"))
                {
                    Add(type);
                }
            }
        }

        Visit(compilation.Assembly.GlobalNamespace, publicOnly: false);

        // Only an assembly that uses this library can carry the attribute
        foreach (var assembly in compilation.SourceModule.ReferencedAssemblySymbols)
        {
            if (assembly.Modules.Any(m => m.ReferencedAssemblies.Any(r => r.Name == "Oproto.Lambda.OpenApi")))
                Visit(assembly.GlobalNamespace, publicOnly: true);
        }

        foreach (var type in GetAssemblyExternalTypes().Keys.OfType<INamedTypeSymbol>())
            Add(type);

        return found.OrderBy(f => f.Key, StringComparer.Ordinal).Select(f => f.Value).ToList();
    }
}
