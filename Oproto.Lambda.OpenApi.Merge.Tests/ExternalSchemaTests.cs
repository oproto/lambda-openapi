using Microsoft.OpenApi;
using Microsoft.OpenApi.Extensions;
using Microsoft.OpenApi.Models;

namespace Oproto.Lambda.OpenApi.Merge.Tests;

/// <summary>
/// A source can reference a schema it does not define (<c>x-external-schemas</c>). Exactly one other source must
/// define it, and the name is never renamed.
/// </summary>
public class ExternalSchemaTests
{
    private static string Consumer(string name, string? inlineCopy = null) => $$"""
        {
          "openapi": "3.0.1",
          "info": { "title": "{{name}}", "version": "1.0" },
          "x-external-schemas": [ "Contact" ],
          "paths": {
            "/{{name}}": {
              "get": {
                "responses": {
                  "200": { "description": "ok", "content": { "application/json": { "schema": { "$ref": "#/components/schemas/Contact" } } } }
                }
              }
            }
          }{{(inlineCopy == null ? "" : $$""", "components": { "schemas": { "Contact": {{inlineCopy}} } }""")}}
        }
        """;

    private static string Owner(string name, string property = "email") => $$"""
        {
          "openapi": "3.0.1",
          "info": { "title": "{{name}}", "version": "1.0" },
          "paths": {},
          "components": { "schemas": { "Contact": { "type": "object", "properties": { "{{property}}": { "type": "string" } } } } }
        }
        """;

    private static (SourceConfiguration, OpenApiDocument) Source(string name, string json)
    {
        var document = OpenApiDocumentReader.Read(json, out var diagnostic);
        Assert.Empty(diagnostic.Errors);
        return (new SourceConfiguration { Name = name, Path = name + ".json" }, document);
    }

    private static string Json(OpenApiDocument document) => document.SerializeAsJson(OpenApiSpecVersion.OpenApi3_0);

    private static MergeResult Merge(params (SourceConfiguration, OpenApiDocument)[] sources) =>
        new OpenApiMerger().Merge(new MergeConfiguration(), sources);

    [Fact]
    public void Reader_LoadsADocumentThatReferencesAnExternalSchema()
    {
        var document = OpenApiDocumentReader.Read(Consumer("orders"), out var diagnostic);

        Assert.Empty(diagnostic.Errors);
        Assert.True(document.Components.Schemas.ContainsKey("Contact"));
    }

    [Fact]
    public void Reader_StillReportsAReferenceThatIsNotDeclared()
    {
        var json = Consumer("orders").Replace("\"x-external-schemas\": [ \"Contact\" ],", "");

        OpenApiDocumentReader.Read(json, out var diagnostic);

        Assert.NotEmpty(diagnostic.Errors);
    }

    [Fact]
    public void OwnerAndConsumers_ProduceOneSchemaWithTheOriginalName()
    {
        var result = Merge(Source("orders", Consumer("orders")), Source("billing", Consumer("billing")), Source("common", Owner("common")));

        Assert.True(result.Success, string.Join("; ", result.Errors));
        Assert.Equal(new[] { "Contact" }, result.Document.Components.Schemas.Keys.ToArray());
        Assert.Contains("email", result.Document.Components.Schemas["Contact"].Properties.Keys);
        Assert.Equal(2, result.Document.Paths.Count);
    }

    [Fact]
    public void TheResultNamesTheOwnerAndTheConsumers()
    {
        var result = Merge(Source("orders", Consumer("orders")), Source("billing", Consumer("billing")), Source("common", Owner("common")));

        var external = Assert.Single(result.ExternalSchemas);
        Assert.Equal("Contact", external.Name);
        Assert.Equal("common", external.Owner);
        Assert.Equal(new[] { "orders", "billing" }, external.Consumers.ToArray());
    }

    [Fact]
    public void TheMergedDocumentHasNoExternalSchemasExtension()
    {
        var result = Merge(Source("orders", Consumer("orders")), Source("common", Owner("common")));

        Assert.DoesNotContain("x-external-schemas", Json(result.Document));
    }

    [Fact]
    public void ReferencesPointToTheOwnersSchema()
    {
        var result = Merge(Source("orders", Consumer("orders")), Source("common", Owner("common")));

        var json = Json(result.Document);
        Assert.Contains("\"$ref\": \"#/components/schemas/Contact\"", json);
    }

    [Fact]
    public void WithoutAnOwner_TheMergeFailsAndNamesTheSchemaAndTheConsumers()
    {
        var result = Merge(Source("orders", Consumer("orders")), Source("billing", Consumer("billing")));

        Assert.False(result.Success);
        var error = Assert.Single(result.Errors);
        Assert.Contains("'Contact'", error);
        Assert.Contains("'orders'", error);
        Assert.Contains("'billing'", error);
        var external = Assert.Single(result.ExternalSchemas);
        Assert.Null(external.Owner);
    }

    [Fact]
    public void OwnersThatAgree_AreOneSchema()
    {
        var result = Merge(Source("orders", Consumer("orders")), Source("a", Owner("a")), Source("b", Owner("b")));

        Assert.True(result.Success, string.Join("; ", result.Errors));
        Assert.Equal(new[] { "Contact" }, result.Document.Components.Schemas.Keys.ToArray());
    }

    [Fact]
    public void OwnersThatDisagree_AreAnError()
    {
        var result = Merge(Source("orders", Consumer("orders")), Source("a", Owner("a")), Source("b", Owner("b", "phone")));

        Assert.False(result.Success);
        var error = Assert.Single(result.Errors);
        Assert.Contains("defined differently", error);
    }

    [Fact]
    public void ASourceThatDeclaresTheSchemaExternal_IsNeverAnOwner_EvenWithACopy()
    {
        var copy = """{ "type": "object", "properties": { "stale": { "type": "string" } } }""";

        var result = Merge(Source("orders", Consumer("orders", copy)), Source("common", Owner("common")));

        Assert.True(result.Success, string.Join("; ", result.Errors));
        var schema = result.Document.Components.Schemas["Contact"];
        Assert.Contains("email", schema.Properties.Keys);
        Assert.DoesNotContain("stale", schema.Properties.Keys);
        Assert.Equal("common", Assert.Single(result.ExternalSchemas).Owner);
    }

    [Fact]
    public void SchemasThatAreNotExternal_KeepTheConflictStrategy()
    {
        var a = Owner("a");
        var b = Owner("b", "phone");

        var result = Merge(Source("a", a), Source("b", b));

        Assert.True(result.Success);
        Assert.Contains("b_Contact", result.Document.Components.Schemas.Keys);
    }
}
