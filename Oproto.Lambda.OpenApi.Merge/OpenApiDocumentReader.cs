namespace Oproto.Lambda.OpenApi.Merge;

using System;
using System.Linq;
using System.Text.Json.Nodes;
using Microsoft.OpenApi.Models;
using Microsoft.OpenApi.Readers;

/// <summary>
/// Reads a source document for the merge. Use it instead of <see cref="OpenApiStringReader"/> for documents that
/// may declare external schemas.
/// </summary>
/// <remarks>
/// A document that references a schema without defining it (see <c>x-external-schemas</c>) is not valid on its own:
/// the reader reports the reference as unresolved. This reader adds an empty schema for each declared name before
/// it reads the document, so the document loads. The merge replaces the empty schema with the definition of the
/// owning source.
/// </remarks>
public static class OpenApiDocumentReader
{
    /// <summary>
    /// Reads an OpenAPI document from JSON text.
    /// </summary>
    /// <param name="json">The document.</param>
    /// <param name="diagnostic">Errors and warnings of the reader.</param>
    public static OpenApiDocument Read(string json, out OpenApiDiagnostic diagnostic)
    {
        if (json == null)
            throw new ArgumentNullException(nameof(json));

        return new OpenApiStringReader().Read(WithExternalPlaceholders(json), out diagnostic);
    }

    private static string WithExternalPlaceholders(string json)
    {
        if (!json.Contains(ExternalSchemas.ExtensionName))
            return json;

        JsonNode? root;
        try
        {
            root = JsonNode.Parse(json);
        }
        catch (System.Text.Json.JsonException)
        {
            // Let the OpenAPI reader report the invalid JSON
            return json;
        }

        if (root is not JsonObject document
            || document[ExternalSchemas.ExtensionName] is not JsonArray names
            || names.Count == 0)
        {
            return json;
        }

        var components = document["components"] as JsonObject;
        if (components == null)
        {
            components = new JsonObject();
            document["components"] = components;
        }

        var schemas = components["schemas"] as JsonObject;
        if (schemas == null)
        {
            schemas = new JsonObject();
            components["schemas"] = schemas;
        }

        foreach (var name in names.OfType<JsonValue>()
                     .Select(n => n.TryGetValue<string>(out var value) ? value : null)
                     .Where(n => !string.IsNullOrWhiteSpace(n)))
        {
            if (!schemas.ContainsKey(name!))
                schemas[name!] = new JsonObject();
        }

        return document.ToJsonString();
    }
}
