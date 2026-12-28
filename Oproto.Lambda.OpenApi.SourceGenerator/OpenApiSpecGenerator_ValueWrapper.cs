using Microsoft.CodeAnalysis;
using Microsoft.OpenApi.Models;

namespace Oproto.Lambda.OpenApi.SourceGenerator;

public partial class OpenApiSpecGenerator
{
    private static readonly DiagnosticDescriptor InvalidValueWrapperDescriptor = new(
        "OPENAPI002",
        "Invalid value wrapper",
        "'{0}' is marked as a value wrapper but is not a generic type with exactly one type argument; it is described as a regular type",
        "Oproto.Lambda.OpenApi",
        DiagnosticSeverity.Warning,
        true);

    /// <summary>
    ///     Value wrappers marked on the assembly, keyed by the unbound definition.
    /// </summary>
    private HashSet<ISymbol>? _assemblyValueWrappers;

    private static bool IsValueWrapperAttribute(AttributeData a) =>
        a.AttributeClass?.Name is "OpenApiValueWrapperAttribute" or "OpenApiValueWrapper";

    private static bool IsValueWrapperTypeAttribute(AttributeData a) =>
        a.AttributeClass?.Name is "OpenApiValueWrapperTypeAttribute" or "OpenApiValueWrapperType";

    private static bool HasValidWrapperShape(INamedTypeSymbol type) =>
        type.IsGenericType && type.TypeArguments.Length == 1;

    /// <summary>
    ///     Returns the type argument when the type is a marked value wrapper.
    /// </summary>
    private bool TryGetWrappedType(ITypeSymbol typeSymbol, out ITypeSymbol wrapped)
    {
        wrapped = null!;

        if (typeSymbol is not INamedTypeSymbol named || !HasValidWrapperShape(named))
            return false;

        var definition = named.OriginalDefinition;
        if (!definition.GetAttributes().Any(IsValueWrapperAttribute)
            && !GetAssemblyValueWrappers().Contains(definition))
            return false;

        wrapped = named.TypeArguments[0];
        return true;
    }

    private HashSet<ISymbol> GetAssemblyValueWrappers()
    {
        if (_assemblyValueWrappers != null)
            return _assemblyValueWrappers;

        _assemblyValueWrappers = new HashSet<ISymbol>(SymbolEqualityComparer.Default);

        if (_currentCompilation == null)
            return _assemblyValueWrappers;

        foreach (var type in GetAssemblyValueWrapperMarks(_currentCompilation).Select(m => m.Type))
            _assemblyValueWrappers.Add(type.OriginalDefinition);

        return _assemblyValueWrappers;
    }

    private static IEnumerable<(INamedTypeSymbol Type, AttributeData Attribute)> GetAssemblyValueWrapperMarks(
        Compilation compilation)
    {
        foreach (var attribute in compilation.Assembly.GetAttributes())
        {
            if (IsValueWrapperTypeAttribute(attribute)
                && attribute.ConstructorArguments.Length > 0
                && attribute.ConstructorArguments[0].Value is INamedTypeSymbol type)
                yield return (type, attribute);
        }
    }

    /// <summary>
    ///     Creates the schema of a value wrapper: the schema of the type argument, with the nullability of the type
    ///     argument. The wrapper never makes the property required.
    /// </summary>
    private OpenApiSchema? TryCreateValueWrapperSchema(ITypeSymbol typeSymbol, ISymbol? memberSymbol)
    {
        if (!TryGetWrappedType(typeSymbol, out var wrapped))
            return null;

        var schema = CreateSchema(wrapped, memberSymbol);
        if (schema == null)
            return null;

        if (wrapped.NullableAnnotation == NullableAnnotation.Annotated && !schema.Nullable)
        {
            // A reference cannot carry siblings, so the nullable reference is wrapped as for any nullable model
            schema = schema.Reference != null
                ? new OpenApiSchema { AllOf = new List<OpenApiSchema> { schema }, Nullable = true }
                : schema;
            schema.Nullable = true;
        }

        return schema;
    }

    /// <summary>
    ///     Reports a marker on a type that is not a generic type with one type argument.
    /// </summary>
    private static void ReportInvalidValueWrappers(Action<Diagnostic> report, Compilation compilation)
    {
        foreach (var (type, attribute) in GetAssemblyValueWrapperMarks(compilation))
        {
            if (!HasValidWrapperShape(type))
                report(Diagnostic.Create(InvalidValueWrapperDescriptor, LocationOf(attribute), type.ToDisplayString()));
        }

        void Visit(INamespaceSymbol ns)
        {
            foreach (var member in ns.GetMembers())
            {
                if (member is INamespaceSymbol child)
                    Visit(child);
                else if (member is INamedTypeSymbol type)
                    VisitType(type);
            }
        }

        void VisitType(INamedTypeSymbol type)
        {
            var attribute = type.GetAttributes().FirstOrDefault(IsValueWrapperAttribute);
            if (attribute != null && !HasValidWrapperShape(type))
                report(Diagnostic.Create(InvalidValueWrapperDescriptor, LocationOf(attribute), type.ToDisplayString()));

            foreach (var nested in type.GetTypeMembers())
                VisitType(nested);
        }

        Visit(compilation.Assembly.GlobalNamespace);
    }

    private static Location LocationOf(AttributeData attribute) =>
        attribute.ApplicationSyntaxReference?.GetSyntax().GetLocation() ?? Location.None;
}
