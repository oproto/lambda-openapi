namespace Oproto.Lambda.OpenApi.Merge;

using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.OpenApi.Any;
using Microsoft.OpenApi.Models;

/// <summary>
/// Schemas that a document references but does not define, because another source owns them.
/// A document lists them in the document-level extension <c>x-external-schemas</c>.
/// </summary>
internal static class ExternalSchemas
{
    public const string ExtensionName = "x-external-schemas";

    /// <summary>
    /// The names a document declares as external, in a stable order.
    /// </summary>
    public static IReadOnlyList<string> Declared(OpenApiDocument document)
    {
        if (document.Extensions == null
            || !document.Extensions.TryGetValue(ExtensionName, out var extension)
            || extension is not OpenApiArray array)
        {
            return Array.Empty<string>();
        }

        return array.OfType<OpenApiString>()
            .Select(s => s.Value)
            .Where(v => !string.IsNullOrWhiteSpace(v))
            .Distinct(StringComparer.Ordinal)
            .OrderBy(v => v, StringComparer.Ordinal)
            .ToList();
    }
}

/// <summary>
/// Describes one external schema of a merge.
/// </summary>
public class ExternalSchemaInfo
{
    /// <summary>
    /// The schema name.
    /// </summary>
    public string Name { get; }

    /// <summary>
    /// The source that defines the schema, or null when no source does.
    /// </summary>
    public string? Owner { get; }

    /// <summary>
    /// The sources that reference the schema without defining it.
    /// </summary>
    public IReadOnlyList<string> Consumers { get; }

    /// <summary>
    /// Creates the description.
    /// </summary>
    public ExternalSchemaInfo(string name, string? owner, IReadOnlyList<string> consumers)
    {
        Name = name ?? throw new ArgumentNullException(nameof(name));
        Owner = owner;
        Consumers = consumers ?? throw new ArgumentNullException(nameof(consumers));
    }
}
