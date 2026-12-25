using Microsoft.OpenApi.Models;
using Microsoft.OpenApi.Readers;

namespace Oproto.Lambda.OpenApi.Merge.Tests;

/// <summary>
/// A reference in the merged document must point to a component the merged document contains. The merge copies
/// schemas and security schemes only, so a source that uses another kind of component produced an invalid document
/// without any message.
/// </summary>
public class UnresolvedReferenceTests
{
    private const string WithSchemaOnly = """
        {
          "openapi": "3.0.1",
          "info": { "title": "a", "version": "1.0" },
          "paths": {
            "/a": {
              "get": {
                "responses": {
                  "200": { "description": "ok", "content": { "application/json": { "schema": { "$ref": "#/components/schemas/Thing" } } } }
                }
              }
            }
          },
          "components": { "schemas": { "Thing": { "type": "object", "properties": { "id": { "type": "string" } } } } }
        }
        """;

    private const string WithSharedParameter = """
        {
          "openapi": "3.0.1",
          "info": { "title": "b", "version": "1.0" },
          "paths": {
            "/b": {
              "get": {
                "parameters": [ { "$ref": "#/components/parameters/PageSize" } ],
                "responses": { "200": { "description": "ok" } }
              }
            }
          },
          "components": {
            "parameters": { "PageSize": { "name": "pageSize", "in": "query", "schema": { "type": "integer" } } }
          }
        }
        """;

    private static (SourceConfiguration, OpenApiDocument) Source(string name, string json)
    {
        var document = new OpenApiStringReader().Read(json, out var diagnostic);
        Assert.Empty(diagnostic.Errors);
        return (new SourceConfiguration { Name = name, Path = name + ".json" }, document);
    }

    private static MergeResult Merge(params (SourceConfiguration, OpenApiDocument)[] sources) =>
        new OpenApiMerger().Merge(new MergeConfiguration(), sources);

    [Fact]
    public void DocumentsWithSchemasOnly_Succeed()
    {
        var result = Merge(Source("a", WithSchemaOnly));

        Assert.True(result.Success);
        Assert.Empty(result.Errors);
    }

    [Fact]
    public void ReferenceToAComponentTheMergeDoesNotCopy_IsAnError()
    {
        var result = Merge(Source("a", WithSchemaOnly), Source("b", WithSharedParameter));

        Assert.False(result.Success);
        var error = Assert.Single(result.Errors);
        Assert.Contains("#/components/parameters/PageSize", error);
        Assert.Contains("#/paths/~1b/get/parameters/0", error);
    }

    [Fact]
    public void TheSameMissingComponent_IsReportedOnce()
    {
        var result = Merge(Source("b", WithSharedParameter), Source("c", WithSharedParameter.Replace("/b", "/c")));

        Assert.False(result.Success);
        Assert.Single(result.Errors);
    }

    [Fact]
    public void RecursiveSchemas_DoNotLoopTheCheck()
    {
        var node = """
            {
              "openapi": "3.0.1",
              "info": { "title": "n", "version": "1.0" },
              "paths": { "/n": { "get": { "responses": { "200": { "description": "ok", "content": { "application/json": { "schema": { "$ref": "#/components/schemas/Node" } } } } } } } },
              "components": { "schemas": { "Node": { "type": "object", "properties": { "parent": { "$ref": "#/components/schemas/Node" } } } } }
            }
            """;

        var result = Merge(Source("n", node));

        Assert.True(result.Success);
    }
}
