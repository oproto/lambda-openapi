using Microsoft.OpenApi.Extensions;
using Microsoft.OpenApi.Models;
using Microsoft.OpenApi.Readers;

namespace Oproto.Lambda.OpenApi.Merge.Tests;

/// <summary>
/// With schemaConflict rename, a renamed schema is written with its own body, and the references inside the schemas
/// of the source that renamed it point at the final name.
/// </summary>
public class SchemaRenameReferenceTests
{
    private const string Catalog = """
        {
          "openapi": "3.0.1",
          "info": { "title": "catalog", "version": "1.0" },
          "paths": {},
          "components": { "schemas": {
            "Address": { "type": "object", "properties": { "Street1": { "type": "string" }, "CountryCode": { "type": "string" } } }
          } }
        }
        """;

    private static OpenApiDocument Read(string json)
    {
        var document = new OpenApiStringReader().Read(json, out var diagnostic);
        Assert.Empty(diagnostic.Errors);
        return document;
    }

    private static OpenApiDocument Merge(string other)
    {
        var config = new MergeConfiguration
        {
            Info = new MergeInfoConfiguration { Title = "merged", Version = "1.0" },
            SchemaConflict = SchemaConflictStrategy.Rename
        };
        var catalog = new SourceConfiguration { Path = "catalog.json", Name = "catalog" };
        var orders = new SourceConfiguration { Path = "orders.json", Name = "orders" };
        var result = new OpenApiMerger().Merge(config, new[] { (catalog, Read(Catalog)), (orders, Read(other)) });
        Assert.True(result.Success);

        // Round trip, as the written document is what clients are generated from
        return new OpenApiStringReader().Read(result.Document.SerializeAsJson(Microsoft.OpenApi.OpenApiSpecVersion.OpenApi3_0), out _);
    }

    private static string Orders(string orderProperties) => $$"""
        {
          "openapi": "3.0.1",
          "info": { "title": "orders", "version": "1.0" },
          "paths": {},
          "components": { "schemas": {
            "Address": { "type": "object", "properties": { "Line1": { "type": "string" }, "Country": { "type": "string" } } },
            "Order": { "type": "object", "properties": { {{orderProperties}} } }
          } }
        }
        """;

    private static string RefId(OpenApiSchema schema) => schema.Reference?.Id ?? "";

    [Fact]
    public void RenamedSchema_IsWrittenWithItsOwnBody_AndNestedReferenceIsRewritten()
    {
        var merged = Merge(Orders("\"BillingAddress\": { \"$ref\": \"#/components/schemas/Address\" }"));
        var schemas = merged.Components.Schemas;

        Assert.Equal(new[] { "CountryCode", "Street1" }, schemas["Address"].Properties.Keys.Order());
        var renamed = schemas["orders_Address"];
        Assert.Equal("object", renamed.Type);
        Assert.Equal(new[] { "Country", "Line1" }, renamed.Properties.Keys.Order());
        Assert.Equal("orders_Address", RefId(schemas["Order"].Properties["BillingAddress"]));
    }

    [Fact]
    public void ReferencesInItemsAndComposition_AreRewritten()
    {
        var merged = Merge(Orders("""
            "Previous": { "type": "array", "items": { "$ref": "#/components/schemas/Address" } },
            "Shipping": { "allOf": [ { "$ref": "#/components/schemas/Address" } ] },
            "Either": { "oneOf": [ { "$ref": "#/components/schemas/Address" } ] },
            "ByName": { "type": "object", "additionalProperties": { "$ref": "#/components/schemas/Address" } },
            "Nested": { "type": "object", "properties": { "Inner": { "type": "array", "items": { "$ref": "#/components/schemas/Address" } } } }
            """));
        var order = merged.Components.Schemas["Order"];

        Assert.Equal("orders_Address", RefId(order.Properties["Previous"].Items));
        Assert.Equal("orders_Address", RefId(order.Properties["Shipping"].AllOf[0]));
        Assert.Equal("orders_Address", RefId(order.Properties["Either"].OneOf[0]));
        Assert.Equal("orders_Address", RefId(order.Properties["ByName"].AdditionalProperties));
        Assert.Equal("orders_Address", RefId(order.Properties["Nested"].Properties["Inner"].Items));
    }
}
