using Microsoft.OpenApi.Models;
using Microsoft.OpenApi.Readers;

namespace Oproto.Lambda.OpenApi.Merge.Tests;

/// <summary>
/// Recursive schemas: the reader resolves $ref into the referenced object, so a type that references itself is a
/// cyclic object graph. Comparing two of them used to recurse until the stack overflowed, which kills the process
/// (the merge Lambda died with "Runtime exited with error: signal: aborted").
/// </summary>
public class RecursiveSchemaTests
{
    private static string Spec(string title, string extraNodeProperty) => $$"""
        {
          "openapi": "3.0.1",
          "info": { "title": "{{title}}", "version": "1.0" },
          "paths": {
            "/{{title}}/nodes": {
              "get": {
                "responses": {
                  "200": { "description": "ok", "content": { "application/json": { "schema": { "$ref": "#/components/schemas/Node" } } } }
                }
              }
            }
          },
          "components": {
            "schemas": {
              "Node": {
                "type": "object",
                "properties": {
                  "name": { "type": "string" },
                  {{extraNodeProperty}}
                  "parent": { "$ref": "#/components/schemas/Node" },
                  "children": { "type": "array", "items": { "$ref": "#/components/schemas/Node" } },
                  "variant": { "oneOf": [ { "$ref": "#/components/schemas/Node" }, { "$ref": "#/components/schemas/Leaf" } ] }
                }
              },
              "Leaf": {
                "type": "object",
                "properties": { "owner": { "$ref": "#/components/schemas/Node" } }
              }
            }
          }
        }
        """;

    private static OpenApiDocument Read(string json)
    {
        var document = new OpenApiStringReader().Read(json, out var diagnostic);
        Assert.Empty(diagnostic.Errors);
        return document;
    }

    [Fact]
    public void IdenticalRecursiveSchemas_AreEqual()
    {
        var a = Read(Spec("a", "")).Components.Schemas["Node"];
        var b = Read(Spec("b", "")).Components.Schemas["Node"];
        Assert.NotSame(a, b);
        Assert.True(SchemaDeduplicator.AreStructurallyEqual(a, b));
    }

    [Fact]
    public void RecursiveSchemas_ThatDiffer_AreNotEqual()
    {
        var a = Read(Spec("a", "")).Components.Schemas["Node"];
        var b = Read(Spec("b", "\"extra\": { \"type\": \"integer\" },")).Components.Schemas["Node"];
        Assert.False(SchemaDeduplicator.AreStructurallyEqual(a, b));
    }

    [Fact]
    public void Merge_OfDocumentsWithTheSameRecursiveSchema_Completes()
    {
        var config = new MergeConfiguration
        {
            Info = new MergeInfoConfiguration { Title = "Merged", Version = "1.0.0" },
            SchemaConflict = SchemaConflictStrategy.Rename
        };
        var documents = new List<(SourceConfiguration, OpenApiDocument)>
        {
            (new SourceConfiguration { Path = "a.json", Name = "a" }, Read(Spec("a", ""))),
            (new SourceConfiguration { Path = "b.json", Name = "b" }, Read(Spec("b", "")))
        };

        var result = new OpenApiMerger().Merge(config, documents);

        Assert.Equal(new[] { "Leaf", "Node" }, result.Document.Components.Schemas.Keys.OrderBy(k => k, StringComparer.Ordinal));
        Assert.Equal(2, result.Document.Paths.Count);
    }
}
