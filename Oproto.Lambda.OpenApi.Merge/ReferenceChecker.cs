namespace Oproto.Lambda.OpenApi.Merge;

using System.Collections.Generic;
using Microsoft.OpenApi.Interfaces;
using Microsoft.OpenApi.Models;
using Microsoft.OpenApi.Services;

/// <summary>
/// Finds references in a document that point to a component the document does not contain.
/// </summary>
internal static class ReferenceChecker
{
    /// <summary>
    /// Returns one message for each distinct reference without a matching component.
    /// </summary>
    /// <param name="document">The merged document.</param>
    /// <param name="ignoredSchemas">Schema names that are already reported by another check.</param>
    public static IReadOnlyList<string> FindUnresolved(
        OpenApiDocument document,
        ISet<string>? ignoredSchemas = null)
    {
        var visitor = new UnresolvedReferenceVisitor(document.Components, ignoredSchemas);
        new OpenApiWalker(visitor).Walk(document);
        return visitor.Unresolved;
    }

    private sealed class UnresolvedReferenceVisitor : OpenApiVisitorBase
    {
        private readonly OpenApiComponents? _components;
        private readonly ISet<string>? _ignoredSchemas;
        private readonly HashSet<string> _seen = new();

        public UnresolvedReferenceVisitor(OpenApiComponents? components, ISet<string>? ignoredSchemas)
        {
            _components = components;
            _ignoredSchemas = ignoredSchemas;
        }

        public List<string> Unresolved { get; } = new();

        public override void Visit(IOpenApiReferenceable referenceable)
        {
            var reference = referenceable.Reference;
            if (reference?.Id == null || reference.IsExternal || Exists(reference))
                return;

            if (reference.Type == ReferenceType.Schema && _ignoredSchemas != null && _ignoredSchemas.Contains(reference.Id))
                return;

            var target = $"#/components/{ComponentsKey(reference.Type)}/{reference.Id}";
            if (_seen.Add(target))
                Unresolved.Add($"{target} is referenced at {PathString} but not defined");
        }

        private bool Exists(OpenApiReference reference) => reference.Type switch
        {
            ReferenceType.Schema => Has(_components?.Schemas, reference.Id),
            ReferenceType.Response => Has(_components?.Responses, reference.Id),
            ReferenceType.Parameter => Has(_components?.Parameters, reference.Id),
            ReferenceType.Example => Has(_components?.Examples, reference.Id),
            ReferenceType.RequestBody => Has(_components?.RequestBodies, reference.Id),
            ReferenceType.Header => Has(_components?.Headers, reference.Id),
            ReferenceType.SecurityScheme => Has(_components?.SecuritySchemes, reference.Id),
            ReferenceType.Link => Has(_components?.Links, reference.Id),
            ReferenceType.Callback => Has(_components?.Callbacks, reference.Id),
            // Tags are not components
            _ => true
        };

        private static bool Has<T>(IDictionary<string, T>? items, string id) => items != null && items.ContainsKey(id);

        private static string ComponentsKey(ReferenceType? type) => type switch
        {
            ReferenceType.Schema => "schemas",
            ReferenceType.Response => "responses",
            ReferenceType.Parameter => "parameters",
            ReferenceType.Example => "examples",
            ReferenceType.RequestBody => "requestBodies",
            ReferenceType.Header => "headers",
            ReferenceType.SecurityScheme => "securitySchemes",
            ReferenceType.Link => "links",
            ReferenceType.Callback => "callbacks",
            _ => "unknown"
        };
    }
}
