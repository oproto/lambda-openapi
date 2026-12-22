# Bad

```csharp
[LambdaFunction]
[RestApi(LambdaHttpMethod.Get, "/items")]
[OpenApiOperation("GetItems", "Lists items")]
public Task<Product?> GetItems() => _service.GetAsync("x");
```

Unknown variable and broken syntax:

```csharp
var x = notDeclaredAnywhere + 1;
```

```csharp
var y = ;
```

```json
{ "name": }
```
