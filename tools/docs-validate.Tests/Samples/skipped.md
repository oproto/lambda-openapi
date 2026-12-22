# Skipped blocks are not compiled

```csharp skip
[OpenApiOperation("GetItems", "Lists items")]
public Task<Product?> GetItems() => _service.GetAsync("x");
```

<!-- docs-test: skip -->
```csharp
this is not even C#
```

```json skip
{ "name": }
```
