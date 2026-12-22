# Snippets that must compile

A statement snippet:

```csharp
var product = await _service.GetAsync("p-1");
Console.WriteLine(product?.Name);
```

An `await` fragment:

```csharp
var products = await _service.ListAsync();
```

A function class with an endpoint; the generator must produce a path for it:

```csharp
[OpenApiTag("Catalog")]
public class CatalogFunctions
{
    [LambdaFunction]
    [RestApi(LambdaHttpMethod.Get, "/catalog/{id}")]
    public Product GetItem([FromRoute] string id) => new Product { Id = id };
}
```

A members-only block with an elided body:

```csharp
[LambdaFunction]
[HttpApi(LambdaHttpMethod.Get, "/products")]
public Task<IEnumerable<Product>> GetProducts()
{
    // Implementation
}

public int Score() => 42;
```

A block that declares its own `Product` type (must not collide with the harness `Product`):

```csharp
public class Product
{
    [OpenApiSchema(Description = "Identifier")]
    public string Sku { get; set; } = string.Empty;
}

var item = new Product { Sku = "s-1" };
```

An expression without its closing semicolon is accepted:

```csharp
_service.GetAsync("p-1")
```

Valid JSON, with a comment and a trailing comma:

```json
{
    // comment
    "name": "value",
}
```
