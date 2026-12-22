# Fixture flag

```csharp fixture=minimal
var marker = new MinimalMarker();
```

The minimal fixture has no `_service`, so this block fails against it:

```csharp fixture=minimal
var product = await _service.GetAsync("p-1");
```

The same block passes against the default fixture:

```csharp
var product = await _service.GetAsync("p-1");
```
