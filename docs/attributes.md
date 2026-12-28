# Attribute Reference

This document provides a comprehensive reference for all attributes available in the Oproto.Lambda.OpenApi library. These attributes allow you to customize the generated OpenAPI specification for your AWS Lambda functions.

## Table of Contents

### Assembly-Level Attributes
- [OpenApiInfoAttribute](#openapiinfoattribute) - API metadata (title, version, description)
- [OpenApiSecuritySchemeAttribute](#openapisecurityschemeattribute) - Security scheme definitions
- [OpenApiServerAttribute](#openapiserverattribute) - Server URL definitions
- [OpenApiTagDefinitionAttribute](#openapitagdefinitionattribute) - Tag definitions with descriptions
- [OpenApiTagGroupAttribute](#openapitaggroupattribute) - Tag grouping for hierarchical organization
- [OpenApiExternalDocsAttribute](#openapiexternaldocsattribute) - External documentation links (also method-level)
- [OpenApiOutputAttribute](#openapioutputattribute) - Emitted by the source generator; not for direct use
- [OpenApiExampleConfigAttribute](#openapiexampleconfigattribute) - Automatic example generation configuration

### Method-Level Attributes
- [OpenApiOperationAttribute](#openapioperationattribute) - Operation metadata (summary, description)
- [OpenApiOperationIdAttribute](#openapioperationidattribute) - Custom operation IDs
- [OpenApiTagAttribute](#openapitagattribute) - Tag assignment for operations
- [OpenApiResponseTypeAttribute](#openapiresponsetypeattribute) - Response type documentation
- [OpenApiResponseHeaderAttribute](#openapiresponseheaderattribute) - Response header documentation
- [OpenApiExampleAttribute](#openapiexampleattribute) - Request/response examples

### Property/Parameter Attributes
- [OpenApiSchemaAttribute](#openapischemaattribute) - Schema customization
- [OpenApiIgnoreAttribute](#openapiignoreattribute) - Exclude from documentation

### Type Attributes
- [OpenApiExternalAttribute](#openapiexternalattribute) - Reference a schema that another source defines
- [OpenApiSchemaSetAttribute](#openapischemasetattribute) - Define the external schemas in this project
- [OpenApiValueWrapperAttribute](#openapivaluewrapperattribute) - Describe a wrapper type as its type argument

---

## OpenApiInfoAttribute

Specifies global OpenAPI document information at the assembly level. Use this attribute to set the API title, version, description, and other metadata that appears in the generated OpenAPI specification's info section.

**Namespace:** `Oproto.Lambda.OpenApi.Attributes`

**Target Types:** `Assembly`

### Constructor Parameters

| Parameter | Type | Required | Default | Description |
|-----------|------|----------|---------|-------------|
| `title` | `string` | Yes | - | The title of the API. |
| `version` | `string` | No | `"1.0.0"` | The version of the API. |

### Properties

| Property | Type | Description |
|----------|------|-------------|
| `Title` | `string` | Gets the title of the API. |
| `Version` | `string` | Gets the version of the API. |
| `Description` | `string` | Gets or sets a description of the API. |
| `TermsOfService` | `string` | Gets or sets the URL to the Terms of Service. |
| `ContactName` | `string` | Gets or sets the contact name. |
| `ContactEmail` | `string` | Gets or sets the contact email. |
| `ContactUrl` | `string` | Gets or sets the contact URL. |
| `LicenseName` | `string` | Gets or sets the license name. |
| `LicenseUrl` | `string` | Gets or sets the license URL. |

### When to Use

Use this attribute at the assembly level to configure the OpenAPI document's info section. This is typically placed in `AssemblyInfo.cs` or at the top of any `.cs` file in your project. Without this attribute, the API title defaults to "API Documentation" and version to "1.0.0".

### Usage Examples

**Basic usage:**

```csharp
[assembly: OpenApiInfo("My API", "1.0.0")]
```

**With description:**

```csharp
[assembly: OpenApiInfo("Products API", "2.0.0", 
    Description = "API for managing products in the catalog")]
```

**Full metadata:**

```csharp
[assembly: OpenApiInfo("E-Commerce API", "1.0.0",
    Description = "Complete e-commerce API for managing products, orders, and customers",
    TermsOfService = "https://example.com/terms",
    ContactName = "API Support",
    ContactEmail = "api-support@example.com",
    ContactUrl = "https://example.com/support",
    LicenseName = "MIT",
    LicenseUrl = "https://opensource.org/licenses/MIT")]
```

---

## OpenApiSecuritySchemeAttribute

Defines a security scheme for the OpenAPI specification. Apply this attribute at the assembly level to define security schemes that can be referenced by endpoints.

**Namespace:** `Oproto.Lambda.OpenApi.Attributes`

**Target Types:** `Assembly`

**Allow Multiple:** Yes

### Constructor Parameters

| Parameter | Type | Required | Description |
|-----------|------|----------|-------------|
| `schemeId` | `string` | Yes | The unique identifier for this security scheme. |

### Properties

| Property | Type | Default | Description |
|----------|------|---------|-------------|
| `Type` | `OpenApiSecuritySchemeType` | `ApiKey` | The type of security scheme (ApiKey, Http, OAuth2, OpenIdConnect). |
| `ApiKeyName` | `string` | `null` | The name of the API key (for ApiKey type). |
| `ApiKeyLocation` | `ApiKeyLocation` | `Header` | The location of the API key (Header, Query, Cookie). |
| `AuthorizationUrl` | `string` | `null` | The authorization URL (for OAuth2 type). |
| `TokenUrl` | `string` | `null` | The token URL (for OAuth2 type). |
| `Scopes` | `string` | `null` | Available scopes in format "scope1:Description 1,scope2:Description 2". |
| `HttpScheme` | `string` | `null` | The HTTP authentication scheme name (for Http type, e.g., "bearer", "basic"). |
| `BearerFormat` | `string` | `null` | The bearer format hint (for Http type with bearer scheme, e.g., "JWT"). |
| `OpenIdConnectUrl` | `string` | `null` | The OpenID Connect URL (for OpenIdConnect type). |
| `Description` | `string` | `null` | A description of the security scheme. |

### When to Use

Use this attribute to define security schemes for your API. Security schemes are only added to the OpenAPI specification when this attribute is present. Without this attribute, no security schemes will be defined.

### Usage Examples

**API Key Authentication:**

```csharp
[assembly: OpenApiSecurityScheme("apiKey",
    Type = OpenApiSecuritySchemeType.ApiKey,
    ApiKeyName = "x-api-key",
    ApiKeyLocation = ApiKeyLocation.Header,
    Description = "API key authentication via header")]
```

**OAuth2 with Authorization Code Flow:**

```csharp
[assembly: OpenApiSecurityScheme("oauth2",
    Type = OpenApiSecuritySchemeType.OAuth2,
    AuthorizationUrl = "https://auth.example.com/authorize",
    TokenUrl = "https://auth.example.com/token",
    Scopes = "read:Read access,write:Write access",
    Description = "OAuth 2.0 authentication")]
```

**Bearer Token (JWT):**

```csharp
[assembly: OpenApiSecurityScheme("bearerAuth",
    Type = OpenApiSecuritySchemeType.Http,
    HttpScheme = "bearer",
    BearerFormat = "JWT",
    Description = "JWT Bearer token authentication")]
```

**Multiple Security Schemes:**

```csharp
[assembly: OpenApiSecurityScheme("apiKey",
    Type = OpenApiSecuritySchemeType.ApiKey,
    ApiKeyName = "x-api-key",
    ApiKeyLocation = ApiKeyLocation.Header)]

[assembly: OpenApiSecurityScheme("oauth2",
    Type = OpenApiSecuritySchemeType.OAuth2,
    AuthorizationUrl = "https://auth.example.com/authorize",
    TokenUrl = "https://auth.example.com/token",
    Scopes = "read:Read access,write:Write access")]
```

---

## OpenApiServerAttribute

Specifies server URLs for the OpenAPI specification. Apply this attribute at the assembly level to define the base URLs where the API is hosted.

**Namespace:** `Oproto.Lambda.OpenApi.Attributes`

**Target Types:** `Assembly`

**Allow Multiple:** Yes

### Constructor Parameters

| Parameter | Type | Required | Description |
|-----------|------|----------|-------------|
| `url` | `string` | Yes | The URL of the server. |

### Properties

| Property | Type | Default | Description |
|----------|------|---------|-------------|
| `Url` | `string` | - | Gets the URL of the server. |
| `Description` | `string` | `null` | Gets or sets a description of the server. |

### When to Use

Use this attribute to define the server URLs where your API is hosted. This is useful for:

- Documenting production, staging, and development environments
- Providing base URLs for API consumers
- Supporting multiple deployment environments in a single specification

When no `[OpenApiServer]` attributes are present, the servers section is omitted from the specification entirely.

### Usage Examples

**Single server:**

```csharp
[assembly: OpenApiServer("https://api.example.com/v1", Description = "Production server")]
```

**Multiple environments:**

```csharp
[assembly: OpenApiServer("https://api.example.com/v1", Description = "Production server")]
[assembly: OpenApiServer("https://staging-api.example.com/v1", Description = "Staging server")]
[assembly: OpenApiServer("https://localhost:5000", Description = "Local development")]
```

---

## OpenApiTagDefinitionAttribute

Defines a tag with metadata for the OpenAPI specification. Tags defined at the assembly level appear in the specification's tags array with descriptions and optional external documentation links.

**Namespace:** `Oproto.Lambda.OpenApi.Attributes`

**Target Types:** `Assembly`

**Allow Multiple:** Yes

### Constructor Parameters

| Parameter | Type | Required | Description |
|-----------|------|----------|-------------|
| `name` | `string` | Yes | The name of the tag. |

### Properties

| Property | Type | Default | Description |
|----------|------|---------|-------------|
| `Name` | `string` | - | Gets the name of the tag. |
| `Description` | `string` | `null` | Gets or sets a description of the tag. |
| `ExternalDocsUrl` | `string` | `null` | Gets or sets the URL for external documentation about this tag. |
| `ExternalDocsDescription` | `string` | `null` | Gets or sets a description for the external documentation. |

### When to Use

Use this attribute to provide rich metadata for tags used in your API. While operations can be assigned to tags using `[OpenApiTag]`, this attribute allows you to:

- Add descriptions that appear in documentation viewers
- Link to external documentation for each tag
- Define tags before they are used by operations

### Usage Examples

**Basic tag definition:**

```csharp
[assembly: OpenApiTagDefinition("Products", Description = "Operations for managing products")]
```

**With external documentation:**

```csharp
[assembly: OpenApiTagDefinition("Orders", 
    Description = "Order management operations",
    ExternalDocsUrl = "https://docs.example.com/orders",
    ExternalDocsDescription = "Complete order API guide")]
```

**Multiple tag definitions:**

```csharp
[assembly: OpenApiTagDefinition("Products", Description = "Product catalog operations")]
[assembly: OpenApiTagDefinition("Orders", Description = "Order management operations")]
[assembly: OpenApiTagDefinition("Admin", 
    Description = "Administrative operations",
    ExternalDocsUrl = "https://docs.example.com/admin")]
```

---

## OpenApiTagGroupAttribute

Defines a tag group for organizing related tags in the OpenAPI specification. Tag groups are rendered using the `x-tagGroups` extension, which is supported by documentation tools like Redoc for hierarchical navigation.

**Namespace:** `Oproto.Lambda.OpenApi.Attributes`

**Target Types:** `Assembly`

**Allow Multiple:** Yes

### Constructor Parameters

| Parameter | Type | Required | Description |
|-----------|------|----------|-------------|
| `name` | `string` | Yes | The name of the tag group. |
| `tags` | `params string[]` | No | The tags that belong to this group. |

### Properties

| Property | Type | Description |
|----------|------|-------------|
| `Name` | `string` | Gets the name of the tag group. |
| `Tags` | `string[]` | Gets the tags that belong to this group. |

### When to Use

Use this attribute to organize your API tags into logical groups for better navigation in documentation tools. Tag groups create a hierarchical structure where:

- Groups appear as top-level categories in the documentation sidebar
- Tags within each group are nested under their parent group
- Operations are organized under their assigned tags

This is particularly useful for large APIs with many endpoints, as it helps users find related operations more easily.

### Usage Examples

**Basic tag grouping:**

```csharp
[assembly: OpenApiTagGroup("User Management", "Users", "Authentication", "Roles")]
```

**Multiple tag groups:**

```csharp
[assembly: OpenApiTagGroup("User Management", "Users", "Authentication", "Roles")]
[assembly: OpenApiTagGroup("Product Catalog", "Products", "Categories", "Inventory")]
[assembly: OpenApiTagGroup("Order Processing", "Orders", "Payments", "Shipping")]
```

**Complete example with tag definitions:**

```csharp
// Define tag metadata
[assembly: OpenApiTagDefinition("Users", Description = "User account operations")]
[assembly: OpenApiTagDefinition("Authentication", Description = "Login and token management")]
[assembly: OpenApiTagDefinition("Products", Description = "Product catalog operations")]
[assembly: OpenApiTagDefinition("Orders", Description = "Order management")]

// Group tags into logical sections
[assembly: OpenApiTagGroup("User Management", "Users", "Authentication")]
[assembly: OpenApiTagGroup("E-Commerce", "Products", "Orders")]
```

### Generated Output

The attribute generates an `x-tagGroups` extension in the OpenAPI specification:

```json
{
  "x-tagGroups": [
    {
      "name": "Product Catalog",
      "tags": ["Categories", "Inventory", "Products"]
    },
    {
      "name": "User Management",
      "tags": ["Authentication", "Roles", "Users"]
    }
  ]
}
```

### Notes

- For deterministic output, tag groups are sorted by name and the tags in each group are sorted alphabetically. The order of the attributes in the source does not matter
- Tags referenced in groups do not need to exist in the API; they will still be included in the group definition
- When merging multiple OpenAPI specifications, tag groups with the same name are merged and their tags are deduplicated

---

## OpenApiExternalDocsAttribute

Specifies external documentation links for the API or individual operations. Can be applied at the assembly level for API-wide documentation or at the method level for operation-specific documentation.

**Namespace:** `Oproto.Lambda.OpenApi.Attributes`

**Target Types:** `Assembly`, `Method`

### Constructor Parameters

| Parameter | Type | Required | Description |
|-----------|------|----------|-------------|
| `url` | `string` | Yes | The URL for the external documentation. |

### Properties

| Property | Type | Default | Description |
|----------|------|---------|-------------|
| `Url` | `string` | - | Gets the URL for the external documentation. |
| `Description` | `string` | `null` | Gets or sets a description of the external documentation. |

### When to Use

Use this attribute to link to external documentation resources:

- **Assembly level**: Links to comprehensive API documentation, tutorials, or guides
- **Method level**: Links to detailed documentation for specific operations

### Usage Examples

**Assembly-level (API-wide) documentation:**

```csharp
[assembly: OpenApiExternalDocs("https://docs.example.com/api", 
    Description = "Full API documentation and tutorials")]
```

**Method-level (operation-specific) documentation:**

```csharp
[LambdaFunction]
[HttpApi(LambdaHttpMethod.Get, "/products/{id}")]
[OpenApiExternalDocs("https://docs.example.com/products/get-by-id", 
    Description = "Detailed guide for retrieving products")]
public Task<Product> GetProduct(string id)
{
    // Implementation
}
```

**Combined usage:**

```csharp
// Assembly level - general API docs
[assembly: OpenApiExternalDocs("https://docs.example.com/api", Description = "API Reference")]

// Method level - specific operation docs
[OpenApiExternalDocs("https://docs.example.com/auth/oauth", Description = "OAuth flow guide")]
public Task<TokenResponse> GetToken([FromBody] TokenRequest request) { }
```

---

## OpenApiResponseTypeAttribute

Specifies the response type for a specific HTTP status code in the OpenAPI specification. Use this attribute to document the actual response types for API operations, especially when the method return type (e.g., `IHttpResult`) doesn't reflect the actual response body.

**Namespace:** `Oproto.Lambda.OpenApi.Attributes`

**Target Types:** `Method`

**Allow Multiple:** Yes

### Constructor Parameters

| Parameter | Type | Required | Default | Description |
|-----------|------|----------|---------|-------------|
| `responseType` | `Type` | Yes | - | The type of the response body. |
| `statusCode` | `int` | No | `200` | The HTTP status code this response applies to. |

### Properties

| Property | Type | Description |
|----------|------|-------------|
| `ResponseType` | `Type` | Gets the type of the response body. |
| `StatusCode` | `int` | Gets the HTTP status code this response applies to. |
| `Description` | `string` | Gets or sets a description of the response. |

### When to Use

Use this attribute when your Lambda functions return `IHttpResult` or similar wrapper types that don't reflect the actual response body. This is common when using patterns like:

- Returning `IHttpResult` from Lambda Annotations
- Using a service layer that wraps responses with status codes
- Returning different types for different status codes

Without this attribute, methods returning `IHttpResult` will have no response schema documented. With this attribute, you can explicitly specify what the API actually returns.

### Usage Examples

**Basic usage with IHttpResult:**

```csharp
[LambdaFunction]
[HttpApi(LambdaHttpMethod.Post, "/products")]
[OpenApiResponseType(typeof(Product), 201, Description = "Returns the created product")]
public async Task<IHttpResult> CreateProduct([FromBody] CreateProductRequest request)
{
    var product = await _service.CreateProduct(request);
    return HttpResults.Created($"/products/{product.Id}", product);
}
```

**Multiple response types:**

```csharp
[LambdaFunction]
[HttpApi(LambdaHttpMethod.Get, "/products/{id}")]
[OpenApiResponseType(typeof(Product), 200, Description = "Returns the product")]
[OpenApiResponseType(typeof(ErrorResponse), 404, Description = "Product not found")]
public async Task<IHttpResult> GetProduct(string id)
{
    var product = await _service.GetProduct(id);
    if (product == null)
        return HttpResults.NotFound(new ErrorResponse { Message = "Product not found" });
    return HttpResults.Ok(product);
}
```

**With paginated responses:**

```csharp
[LambdaFunction]
[HttpApi(LambdaHttpMethod.Post, "/products/query")]
[OpenApiResponseType(typeof(PagedResult<Product>), 200, Description = "Returns paginated products")]
[OpenApiResponseType(typeof(ValidationError), 400, Description = "Invalid query parameters")]
public async Task<IHttpResult> QueryProducts([FromBody] QueryRequest request)
{
    // Implementation
}
```

**Void response (no content):**

```csharp
[LambdaFunction]
[HttpApi(LambdaHttpMethod.Delete, "/products/{id}")]
[OpenApiResponseType(null, 204, Description = "Product deleted successfully")]
[OpenApiResponseType(typeof(ErrorResponse), 404, Description = "Product not found")]
public async Task<IHttpResult> DeleteProduct(string id)
{
    await _service.DeleteProduct(id);
    return HttpResults.NewResult(System.Net.HttpStatusCode.NoContent);
}
```

### Behavior

When `[OpenApiResponseType]` attributes are present on a method:
- The generator uses these attributes to define response schemas
- The method's return type is ignored for response documentation
- Error responses (400, 401, 403, 500) are still added automatically unless explicitly specified

When no `[OpenApiResponseType]` attributes are present:
- If the return type is `IHttpResult` or similar, no response schema is documented
- Otherwise, the return type is used as the 200 response schema (with Task unwrapping)

---

## OpenApiOperationAttribute

Provides additional OpenAPI operation information for methods. Use this attribute to add metadata to API operations such as summary, description, deprecation status, and operation ID.

**Namespace:** `Oproto.Lambda.OpenApi.Attributes`

**Target Types:** `Method`

### Properties

| Property | Type | Required | Default | Description |
|----------|------|----------|---------|-------------|
| `Summary` | `string` | No | `null` | A short summary of what the operation does. Displayed as the operation title in documentation. |
| `Description` | `string` | No | `null` | A detailed explanation of the operation behavior. Supports markdown formatting. |
| `Deprecated` | `bool` | No | `false` | Indicates whether the operation is deprecated. Can also be set using `[Obsolete]`. |
| `OperationId` | `string` | No | `null` | A custom operation ID for code generation. If not specified, generated from method name. |

### When to Use

Apply this attribute to Lambda function methods to provide human-readable documentation that will appear in the generated OpenAPI specification. The summary appears as a brief title, while the description can contain more detailed information about the operation's behavior, expected inputs, and outputs.

This attribute values override XML documentation comments when both are present.

### Deprecation

Operations can be marked as deprecated in two ways:
- Using `[OpenApiOperation(Deprecated = true)]`
- Using the standard `[Obsolete]` attribute (which also captures the deprecation message)

Both approaches work, and can be combined. The `[Obsolete]` attribute is recommended when you also want compiler warnings.

### Usage Examples

**Basic usage:**

```csharp
[LambdaFunction]
[HttpApi(LambdaHttpMethod.Get, "/products/{id}")]
[OpenApiOperation(
    Summary = "Get product by ID",
    Description = "Retrieves a single product by its unique identifier. Returns 404 if the product is not found.")]
public Task<Product> GetProduct(string id)
{
    // Implementation
}
```

**With operation ID:**

```csharp
[LambdaFunction]
[HttpApi(LambdaHttpMethod.Get, "/products")]
[OpenApiOperation(
    Summary = "List all products",
    OperationId = "listAllProducts")]
public Task<IEnumerable<Product>> GetProducts()
{
    // Implementation
}
```

**Deprecated operation:**

```csharp
[LambdaFunction]
[HttpApi(LambdaHttpMethod.Get, "/products/legacy")]
[OpenApiOperation(
    Summary = "Legacy product list",
    Description = "This endpoint is deprecated. Use GET /products instead.",
    Deprecated = true)]
public Task<IEnumerable<Product>> GetProductsLegacy()
{
    // Implementation
}

// Or using [Obsolete] for compiler warnings too:
[LambdaFunction]
[HttpApi(LambdaHttpMethod.Get, "/products/old")]
[Obsolete("Use GET /products instead")]
public Task<IEnumerable<Product>> GetProductsOld()
{
    // Implementation
}
```

---

## OpenApiOperationIdAttribute

Specifies a custom operation ID for an API operation. Operation IDs are used by code generators to create meaningful method names in client SDKs.

**Namespace:** `Oproto.Lambda.OpenApi.Attributes`

**Target Types:** `Method`

### Constructor Parameters

| Parameter | Type | Required | Description |
|-----------|------|----------|-------------|
| `operationId` | `string` | Yes | The custom operation ID. |

### Properties

| Property | Type | Description |
|----------|------|-------------|
| `OperationId` | `string` | Gets the custom operation ID. |

### When to Use

Use this attribute when you want to:

- Override the auto-generated operation ID (which defaults to the method name)
- Ensure consistent naming across API versions
- Follow specific naming conventions for client SDK generation

Without this attribute, the generator creates operation IDs based on the method name and ensures uniqueness by appending numeric suffixes if needed.

### Usage Examples

**Basic usage:**

```csharp
[LambdaFunction]
[HttpApi(LambdaHttpMethod.Get, "/products")]
[OpenApiOperationId("listAllProducts")]
public Task<IEnumerable<Product>> GetProducts()
{
    // Implementation
}
```

**RESTful naming convention:**

```csharp
[LambdaFunction]
[HttpApi(LambdaHttpMethod.Get, "/products/{id}")]
[OpenApiOperationId("getProductById")]
public Task<Product> GetProduct(string id) { }

[LambdaFunction]
[HttpApi(LambdaHttpMethod.Post, "/products")]
[OpenApiOperationId("createProduct")]
public Task<Product> CreateProduct([FromBody] CreateProductRequest request) { }

[LambdaFunction]
[HttpApi(LambdaHttpMethod.Put, "/products/{id}")]
[OpenApiOperationId("updateProduct")]
public Task<Product> UpdateProduct(string id, [FromBody] UpdateProductRequest request) { }

[LambdaFunction]
[HttpApi(LambdaHttpMethod.Delete, "/products/{id}")]
[OpenApiOperationId("deleteProduct")]
public Task DeleteProduct(string id) { }
```

---

## OpenApiTagAttribute

Specifies OpenAPI tag information for grouping operations. Tags can be used to group operations by resources or any other qualifier in the generated documentation.

**Namespace:** `Oproto.Lambda.OpenApi.Attributes`

**Target Types:** `Class`, `Method`, `Parameter`, `Property`

**Allow Multiple:** Yes

### Constructor Parameters

| Parameter | Type | Required | Default | Description |
|-----------|------|----------|---------|-------------|
| `tag` | `string` | Yes | - | The tag name used for grouping operations. |
| `description` | `string` | No | `null` | Optional description of the tag. |

### Properties

| Property | Type | Description |
|----------|------|-------------|
| `Tag` | `string` | Gets the tag name used for grouping operations. |
| `Description` | `string` | Gets the description of the tag. |

### When to Use

Use this attribute to organize your API operations into logical groups. Tags help API consumers navigate large APIs by grouping related operations together.

### Tag Inheritance Behavior

The `[OpenApiTag]` attribute supports class-level inheritance with the following rules:

1. **Class-level tags**: When applied to a class, all methods in that class inherit the tag(s)
2. **Method-level precedence**: When a method has its own `[OpenApiTag]` attribute(s), they completely override any class-level tags
3. **Multiple tags**: Both class and method levels support multiple `[OpenApiTag]` attributes
4. **Default tag**: If neither the class nor method has any tags, the operation is assigned to the "Default" tag

### Usage Examples

**Class-level tag inheritance:**

```csharp
// All methods in this class inherit the "Products" tag
[OpenApiTag("Products")]
public class ProductFunctions
{
    [LambdaFunction]
    [HttpApi(LambdaHttpMethod.Get, "/products")]
    public Task<IEnumerable<Product>> GetProducts() { }  // Tagged: Products

    [LambdaFunction]
    [HttpApi(LambdaHttpMethod.Post, "/products")]
    public Task<Product> CreateProduct([FromBody] CreateProductRequest request) { }  // Tagged: Products

    [LambdaFunction]
    [HttpApi(LambdaHttpMethod.Get, "/products/{id}")]
    public Task<Product> GetProduct(string id) { }  // Tagged: Products
}
```

**Method-level tags override class-level:**

```csharp
[OpenApiTag("Products")]
public class ProductFunctions
{
    [LambdaFunction]
    [HttpApi(LambdaHttpMethod.Get, "/products")]
    public Task<IEnumerable<Product>> GetProducts() { }  // Tagged: Products (inherited)

    [LambdaFunction]
    [HttpApi(LambdaHttpMethod.Get, "/products/admin")]
    [OpenApiTag("Admin")]  // Overrides class-level tag
    public Task<IEnumerable<Product>> GetProductsAdmin() { }  // Tagged: Admin (NOT Products)
}
```

**Multiple tags at class level:**

```csharp
[OpenApiTag("Products")]
[OpenApiTag("Catalog")]
public class ProductFunctions
{
    [LambdaFunction]
    [HttpApi(LambdaHttpMethod.Get, "/products")]
    public Task<IEnumerable<Product>> GetProducts() { }  // Tagged: Products, Catalog
}
```

**Mixed inheritance example:**

```csharp
[OpenApiTag("Orders")]
public class OrderFunctions
{
    [LambdaFunction]
    [HttpApi(LambdaHttpMethod.Get, "/orders")]
    public Task<IEnumerable<Order>> GetOrders() { }  // Tagged: Orders (inherited)

    [LambdaFunction]
    [HttpApi(LambdaHttpMethod.Get, "/orders/{id}/items")]
    [OpenApiTag("Order Items")]
    public Task<IEnumerable<OrderItem>> GetOrderItems(string id) { }  // Tagged: Order Items (overrides)

    [LambdaFunction]
    [HttpApi(LambdaHttpMethod.Post, "/orders/{id}/refund")]
    [OpenApiTag("Refunds")]
    [OpenApiTag("Admin")]
    public Task<Refund> RefundOrder(string id) { }  // Tagged: Refunds, Admin (overrides)
}
```

---

## OpenApiResponseHeaderAttribute

Specifies response headers for an API operation. Use this attribute to document headers that are returned in API responses.

**Namespace:** `Oproto.Lambda.OpenApi.Attributes`

**Target Types:** `Method`

**Allow Multiple:** Yes

### Constructor Parameters

| Parameter | Type | Required | Description |
|-----------|------|----------|-------------|
| `name` | `string` | Yes | The name of the response header. |

### Properties

| Property | Type | Default | Description |
|----------|------|---------|-------------|
| `Name` | `string` | - | Gets the name of the response header. |
| `StatusCode` | `int` | `200` | Gets or sets the HTTP status code this header applies to. |
| `Description` | `string` | `null` | Gets or sets a description of the header. |
| `Type` | `Type` | `typeof(string)` | Gets or sets the type of the header value. |
| `Required` | `bool` | `false` | Gets or sets whether the header is required. |

### When to Use

Use this attribute to document response headers that your API returns. This is useful for:

- Pagination headers (X-Total-Count, X-Page-Size)
- Rate limiting headers (X-Rate-Limit-Remaining)
- Request tracking headers (X-Request-Id)
- Custom application headers

### Usage Examples

**Basic header:**

```csharp
[LambdaFunction]
[HttpApi(LambdaHttpMethod.Get, "/products/{id}")]
[OpenApiResponseHeader("X-Request-Id", Description = "Unique request identifier for tracing")]
public Task<Product> GetProduct(string id)
{
    // Implementation
}
```

**Multiple headers with types:**

```csharp
[LambdaFunction]
[HttpApi(LambdaHttpMethod.Get, "/products")]
[OpenApiResponseHeader("X-Total-Count", Description = "Total number of products", Type = typeof(int))]
[OpenApiResponseHeader("X-Page-Size", Description = "Number of products per page", Type = typeof(int))]
[OpenApiResponseHeader("X-Has-More", Description = "Whether more pages exist", Type = typeof(bool))]
public Task<IEnumerable<Product>> GetProducts([FromQuery] int page = 1)
{
    // Implementation
}
```

**Headers for different status codes:**

```csharp
[LambdaFunction]
[HttpApi(LambdaHttpMethod.Post, "/products")]
[OpenApiResponseHeader("Location", StatusCode = 201, Description = "URL of the created resource")]
[OpenApiResponseHeader("X-Request-Id", StatusCode = 201, Description = "Request identifier")]
[OpenApiResponseHeader("Retry-After", StatusCode = 429, Description = "Seconds to wait before retrying", Type = typeof(int))]
public Task<Product> CreateProduct([FromBody] CreateProductRequest request)
{
    // Implementation
}
```

**Required header:**

```csharp
[LambdaFunction]
[HttpApi(LambdaHttpMethod.Get, "/products")]
[OpenApiResponseHeader("X-Api-Version", Description = "API version", Required = true)]
public Task<IEnumerable<Product>> GetProducts()
{
    // Implementation
}
```

---

## OpenApiExampleAttribute

Specifies request or response examples for an API operation. Use this attribute to provide JSON examples that help API consumers understand expected payloads.

**Namespace:** `Oproto.Lambda.OpenApi.Attributes`

**Target Types:** `Method`

**Allow Multiple:** Yes

### Constructor Parameters

| Parameter | Type | Required | Description |
|-----------|------|----------|-------------|
| `name` | `string` | Yes | The name of the example. |
| `value` | `string` | Yes | The JSON string value of the example. |

### Properties

| Property | Type | Default | Description |
|----------|------|---------|-------------|
| `Name` | `string` | - | Gets the name of the example. |
| `Value` | `string` | - | Gets the JSON string value of the example. |
| `StatusCode` | `int` | `200` | Gets or sets the HTTP status code this example applies to (for response examples). |
| `IsRequestExample` | `bool` | `false` | Gets or sets whether this is a request body example. |

### When to Use

Use this attribute to provide concrete examples of request and response payloads. Examples help API consumers:

- Understand the expected data format
- Test API calls with realistic data
- Generate sample code in documentation tools

### Usage Examples

**Response example:**

```csharp
[LambdaFunction]
[HttpApi(LambdaHttpMethod.Get, "/products/{id}")]
[OpenApiExample("Single Product", 
    "{\"id\": \"123\", \"name\": \"Widget Pro\", \"price\": 29.99, \"category\": \"Electronics\"}", 
    StatusCode = 200)]
public Task<Product> GetProduct(string id)
{
    // Implementation
}
```

**Request example:**

```csharp
[LambdaFunction]
[HttpApi(LambdaHttpMethod.Post, "/products")]
[OpenApiExample("Create Product Request", 
    "{\"name\": \"New Widget\", \"price\": 19.99, \"category\": \"Electronics\"}", 
    IsRequestExample = true)]
public Task<Product> CreateProduct([FromBody] CreateProductRequest request)
{
    // Implementation
}
```

**Multiple examples:**

```csharp
[LambdaFunction]
[HttpApi(LambdaHttpMethod.Post, "/products")]
[OpenApiExample("Basic Product", 
    "{\"name\": \"Simple Widget\", \"price\": 9.99}", 
    IsRequestExample = true)]
[OpenApiExample("Full Product", 
    "{\"name\": \"Premium Widget\", \"price\": 49.99, \"category\": \"Premium\", \"description\": \"High-end widget\"}", 
    IsRequestExample = true)]
[OpenApiExample("Created Response", 
    "{\"id\": \"456\", \"name\": \"Simple Widget\", \"price\": 9.99}", 
    StatusCode = 200)]
public Task<Product> CreateProduct([FromBody] CreateProductRequest request)
{
    // Implementation
}
```

**Examples for different status codes:**

```csharp
[LambdaFunction]
[HttpApi(LambdaHttpMethod.Get, "/products/{id}")]
[OpenApiResponseType(typeof(Product), 200)]
[OpenApiResponseType(typeof(ErrorResponse), 404)]
[OpenApiExample("Found Product", 
    "{\"id\": \"123\", \"name\": \"Widget\"}", 
    StatusCode = 200)]
[OpenApiExample("Not Found Error", 
    "{\"message\": \"Product not found\", \"errorCode\": \"PRODUCT_NOT_FOUND\"}", 
    StatusCode = 404)]
public Task<IHttpResult> GetProduct(string id)
{
    // Implementation
}
```

---

## OpenApiSchemaAttribute

Provides additional OpenAPI schema information for properties and parameters. Use this attribute to specify validation rules, formats, and examples for schema generation.

**Namespace:** `Oproto.Lambda.OpenApi.Attributes`

**Target Types:** `Property`, `Parameter`

### Properties

| Property | Type | Required | Default | Description |
|----------|------|----------|---------|-------------|
| `Description` | `string` | No | `null` | The description of the schema property. |
| `Format` | `string` | No | `null` | The format of the schema property (e.g., `"date-time"`, `"email"`, `"uuid"`, `"uri"`). |
| `Example` | `string` | No | `null` | An example value for the schema property. |
| `Pattern` | `string` | No | `null` | A regular expression pattern that the value must match. |
| `Minimum` | `double` | No | `0` | The minimum value for numeric properties. |
| `Maximum` | `double` | No | `0` | The maximum value for numeric properties. |
| `ExclusiveMinimum` | `bool` | No | `false` | Whether the minimum value is exclusive. |
| `ExclusiveMaximum` | `bool` | No | `false` | Whether the maximum value is exclusive. |
| `MinLength` | `int` | No | `0` | The minimum length for string properties. |
| `MaxLength` | `int` | No | `0` | The maximum length for string properties. |
| `Required` | `bool` | No | `false` | Marks a `[FromQuery]` parameter as `required: true`. Has no effect on properties. |

A `[FromQuery]` parameter is also required without this property when it is a non-nullable value type with no default value (`int limit`, `Guid companyId`). Nullable value types, parameters with a default value, and reference types such as `string` stay optional unless `Required = true` is set:

```csharp
[LambdaFunction]
[RestApi(LambdaHttpMethod.Get, "/orders")]
public Task<IEnumerable<Order>> GetOrders(
    [FromQuery, OpenApiSchema(Required = true)] string companyId,  // required: true
    [FromQuery] int limit,                                         // required: true (non-nullable value type)
    [FromQuery] int? offset,                                       // optional
    [FromQuery] int pageSize = 50)                                 // optional
{
    // Implementation
}
```

### When to Use

Apply this attribute to model properties or method parameters to provide detailed schema information in the OpenAPI specification. This helps API consumers understand the expected format, constraints, and examples for each field.

### Usage Examples

**Basic property documentation:**

```csharp
public class Product
{
    [OpenApiSchema(Description = "Unique product identifier", Format = "uuid")]
    public string Id { get; set; }

    [OpenApiSchema(Description = "Product name", MinLength = 1, MaxLength = 200)]
    public string Name { get; set; }

    [OpenApiSchema(Description = "Product price in USD", Minimum = 0)]
    public decimal Price { get; set; }
}
```

**With examples for request models:**

```csharp
public class CreateProductRequest
{
    [OpenApiSchema(
        Description = "Product name",
        MinLength = 1,
        MaxLength = 200,
        Example = "Widget Pro")]
    public string Name { get; set; }

    [OpenApiSchema(
        Description = "Product price in USD",
        Minimum = 0.01,
        Example = "29.99")]
    public decimal Price { get; set; }

    [OpenApiSchema(
        Description = "Product category",
        Example = "Electronics")]
    public string Category { get; set; }
}
```

**With pattern validation:**

```csharp
public class User
{
    [OpenApiSchema(
        Description = "User email address",
        Format = "email",
        Pattern = @"^[a-zA-Z0-9._%+-]+@[a-zA-Z0-9.-]+\.[a-zA-Z]{2,}$")]
    public string Email { get; set; }

    [OpenApiSchema(
        Description = "Phone number in E.164 format",
        Pattern = @"^\+[1-9]\d{1,14}$",
        Example = "+14155551234")]
    public string PhoneNumber { get; set; }
}
```

**With numeric constraints:**

```csharp
public class PaginationRequest
{
    [OpenApiSchema(
        Description = "Page number (1-based)",
        Minimum = 1,
        Example = "1")]
    public int Page { get; set; }

    [OpenApiSchema(
        Description = "Number of items per page",
        Minimum = 1,
        Maximum = 100,
        Example = "20")]
    public int PageSize { get; set; }
}
```

---

## OpenApiIgnoreAttribute

Indicates that a property or parameter should be excluded from OpenAPI documentation. Use this attribute to hide internal or implementation-specific members from the API documentation.

**Namespace:** `Oproto.Lambda.OpenApi.Attributes`

**Target Types:** `Parameter`, `Property`

### When to Use

Apply this attribute to properties or parameters that should not appear in the generated OpenAPI specification. This is useful for:

- Internal tracking fields (e.g., creation timestamps, audit fields)
- Implementation details that are not part of the public API contract
- Properties populated by the system rather than the API consumer
- Sensitive fields that should not be documented

### Usage Example

```csharp
public class Product
{
    [OpenApiSchema(Description = "Unique product identifier")]
    public string Id { get; set; }

    [OpenApiSchema(Description = "Product name")]
    public string Name { get; set; }

    [OpenApiSchema(Description = "Product price in USD")]
    public decimal Price { get; set; }

    // This property will not appear in the OpenAPI schema
    [OpenApiIgnore]
    public DateTime InternalCreatedAt { get; set; }

    // Internal audit field - excluded from documentation
    [OpenApiIgnore]
    public string LastModifiedBy { get; set; }
}
```

**Ignoring method parameters:**

```csharp
[LambdaFunction]
[HttpApi(LambdaHttpMethod.Get, "/products")]
public Task<IEnumerable<Product>> GetProducts(
    [FromQuery] int limit,
    [FromQuery] string category,
    [OpenApiIgnore] ILambdaContext context) // Lambda context is not part of the API
{
    // Implementation
}
```

---

## OpenApiExternalAttribute

Marks a type as external: another source defines its schema, so the specification references it and does not define it. Use it for a model that several services share, so the schema is defined once. `OpenApiExternalTypeAttribute` does the same for a type from an assembly you cannot edit.

**Namespace:** `Oproto.Lambda.OpenApi.Attributes`

**Target Types:** `Class`, `Struct`, `Enum`, `Interface` (`OpenApiExternalTypeAttribute`: `Assembly`)

### What the generator emits

A property, parameter or response of an external type becomes a reference:

```json
{ "Customer": { "$ref": "#/components/schemas/Contact" } }
```

- The schema is not added to `components.schemas`, and the members of the type are not visited, so types that only the external type uses do not appear either.
- The name is listed in the document-level extension `x-external-schemas`, which the [merge tool](merge-tool.md#external-schemas) uses to find the source that defines it.
- The specification of the project is not complete on its own: tools that read it alone report an unresolved reference. The merged document is complete.

### Usage Example

```csharp
[OpenApiExternal]
public class Contact
{
    public string Email { get; set; }
}

public class Order
{
    public string Id { get; set; }
    public Contact Customer { get; set; }
}
```

The schema name is the type name. A generic type includes its type arguments (`Optional<decimal>` is `OptionalOfDecimal`). To choose the name, pass it:

```csharp
[OpenApiExternal("CustomerContact")]
public class PersonContact
{
    public string Email { get; set; }
}
```

For a type from another assembly, mark it on your assembly. An unbound generic type marks every construction. The attribute goes before the type declarations of the file; here the shared types are shown in the same file for completeness:

```csharp
using Oproto.Lambda.OpenApi.Attributes;

[assembly: OpenApiExternalType(typeof(Shared.Models.Contact))]
[assembly: OpenApiExternalType(typeof(Shared.Models.Optional<>))]

namespace Shared.Models
{
    public class Contact
    {
        public string Email { get; set; }
    }

    public readonly struct Optional<T>
    {
        public T Value { get; init; }
    }
}
```

### Notes

- A nullable external property is a plain `$ref`; `nullable` is not written beside it.
- The definition comes from a project with [`OpenApiSchemaSetAttribute`](#openapischemasetattribute). A project that defines a type in its own specification must not mark that type external, unless it is also a schema set.

---

## OpenApiSchemaSetAttribute

Makes the specification of the project define the external schemas. Use it in the one project that owns the shared models, so the services that reference them with [`OpenApiExternalAttribute`](#openapiexternalattribute) have a source that defines them.

**Namespace:** `Oproto.Lambda.OpenApi.Attributes`

**Target Types:** `Assembly`

### What the specification contains

The generator adds the schema of every non-generic external type that the project can see:

- types of the project and of the referenced assemblies that carry `[OpenApiExternal]`
- types that the project lists with `[assembly: OpenApiExternalType(typeof(...))]`

Types that these use are defined as usual, another external type is a `$ref` to its own definition, and `x-external-schemas` does not list the names, because this document is their owner. A generic external type is not defined, because it has no single schema.

The project needs no functions. Its specification has no paths, and the merge takes it like the specification of any other source.

### Usage Example

```csharp
using Oproto.Lambda.OpenApi.Attributes;

[assembly: OpenApiSchemaSet]
[assembly: OpenApiExternalType(typeof(Shared.Models.Contact))]

namespace Shared.Models
{
    public class Contact
    {
        public string Email { get; set; }
    }
}
```

---

## OpenApiOutputAttribute

Carries the generated specification from the source generator to the build task. The source generator emits this attribute itself, with the specification JSON as its first argument; do not apply it in your own code.

**Namespace:** `Oproto.Lambda.OpenApi.Attributes`

**Target Types:** `Assembly`

### Do not apply it yourself

The generator adds `[assembly: OpenApiOutput(...)]` to every project with OpenAPI-annotated functions, and the attribute allows only one instance per assembly. A second one in your code fails the build:

```csharp skip
// ❌ Fails with CS0579: Duplicate 'OpenApiOutput' attribute
[assembly: OpenApiOutput("Products API", "docs/api/openapi.json")]
```

### Changing the output location

Set the `OpenApiOutputPath` MSBuild property in your project file instead. See [Configuration](configuration.md):

```xml
<PropertyGroup>
  <OpenApiOutputPath>docs/api/openapi.json</OpenApiOutputPath>
</PropertyGroup>
```

One project produces one specification. To publish several APIs, generate one specification per project and combine them with the [merge tool](merge-tool.md) if needed.

---

## OpenApiExampleConfigAttribute

Configures automatic example generation behavior at the assembly level. Use this attribute to control how examples are automatically generated for request and response schemas.

**Namespace:** `Oproto.Lambda.OpenApi.Attributes`

**Target Types:** `Assembly`

### Properties

| Property | Type | Default | Description |
|----------|------|---------|-------------|
| `ComposeFromProperties` | `bool` | `true` | Whether to automatically compose examples from property-level examples. |
| `GenerateDefaults` | `bool` | `false` | Whether to generate default examples for properties without explicit examples. |

### When to Use

Use this attribute to control automatic example generation behavior:

- **Example Composition**: When enabled (default), the generator builds complete example objects by combining individual property examples defined via `[OpenApiSchema(Example = "...")]`.
- **Default Generation**: When enabled, the generator creates sensible default examples based on property types, formats, and constraints for properties without explicit example values.

### Usage Examples

**Enable both composition and default generation:**

```csharp
[assembly: OpenApiExampleConfig(ComposeFromProperties = true, GenerateDefaults = true)]
```

**Disable automatic example composition:**

```csharp
[assembly: OpenApiExampleConfig(ComposeFromProperties = false)]
```

**Enable only default generation:**

```csharp
[assembly: OpenApiExampleConfig(ComposeFromProperties = false, GenerateDefaults = true)]
```

### How Example Composition Works

When `ComposeFromProperties` is enabled, the generator automatically builds example objects from property-level examples:

```csharp
public class CreateProductRequest
{
    [OpenApiSchema(Description = "Product name", Example = "Widget Pro")]
    public string Name { get; set; }

    [OpenApiSchema(Description = "Price in USD", Example = "29.99")]
    public decimal Price { get; set; }

    [OpenApiSchema(Description = "Product category", Example = "Electronics")]
    public string Category { get; set; }
}
```

This automatically generates the following example in the OpenAPI specification:

```json
{
  "name": "Widget Pro",
  "price": 29.99,
  "category": "Electronics"
}
```

### How Default Generation Works

When `GenerateDefaults` is enabled, the generator creates examples for properties without explicit values:

| Property Type/Format | Generated Example |
|---------------------|-------------------|
| `string` (email format) | `"user@example.com"` |
| `string` (uuid format) | `"550e8400-e29b-41d4-a716-446655440000"` |
| `string` (date-time format) | `"2024-01-15T10:30:00Z"` |
| `string` (date format) | `"2024-01-15"` |
| `string` (uri format) | `"https://example.com"` |
| `int`, `long` | `0` |
| `double`, `decimal` | `0.0` |
| `bool` | `false` |
| `string` (no format) | `"string"` |

For properties with constraints, the generator respects `Minimum`, `Maximum`, `MinLength`, and `MaxLength` values.

### Precedence Rules

1. Explicit `[OpenApiExample]` attributes always take precedence over composed examples
2. Property-level `[OpenApiSchema(Example = "...")]` values are used for composition
3. Default generation only applies when no explicit example is provided and `GenerateDefaults` is enabled---

## Deprecation Support

The generator automatically detects the standard .NET `[Obsolete]` attribute and marks operations as deprecated in the OpenAPI specification.

### Behavior

- When a method has `[Obsolete]`, the operation's `deprecated` field is set to `true`
- When `[Obsolete]` includes a message, that message is appended to the operation description
- Methods without `[Obsolete]` do not include the deprecated field

### Usage Example

```csharp
[LambdaFunction]
[HttpApi(LambdaHttpMethod.Delete, "/products/{id}")]
[OpenApiOperation(Summary = "Delete a product")]
[Obsolete("Use the archive endpoint instead. This endpoint will be removed in v2.0.")]
public Task DeleteProduct(string id)
{
    // Implementation
}
```

This generates:

```json
{
  "delete": {
    "summary": "Delete a product",
    "description": "Deprecated: Use the archive endpoint instead. This endpoint will be removed in v2.0.",
    "deprecated": true
  }
}
```

---

## See Also

- [Getting Started Guide](getting-started.md) - Quick start guide for using Oproto.Lambda.OpenApi
- [Configuration Guide](configuration.md) - MSBuild configuration options
- [Examples Project](../Oproto.Lambda.OpenApi.Examples/) - Complete working examples

---

## OpenApiValueWrapperAttribute

Marks a generic type with one type argument as a value wrapper. A property of that type is described as the type argument and is never required. Use it for a type that adds "may be omitted" to a value, such as `Patch<T>` for partial updates. `OpenApiValueWrapperTypeAttribute` does the same for a type from an assembly you cannot edit.

**Namespace:** `Oproto.Lambda.OpenApi.Attributes`

**Target Types:** `Class`, `Struct` (`OpenApiValueWrapperTypeAttribute`: `Assembly`)

Only marked types are unwrapped. An unmarked generic such as `Page<T>` keeps its own properties.

### What the generator emits

| C# property | in `required` | schema | valid on the wire |
|---|---|---|---|
| `int` | yes | `integer` | value |
| `int?` | yes | `integer`, nullable | null, value |
| `Patch<int>` | no | `integer` | absent, value |
| `Patch<int?>` | no | `integer`, nullable | absent, null, value |

- The schema is the schema of the type argument, including `$ref`, enums, collections and dictionaries, and the `[OpenApiSchema]` settings and XML documentation of the property.
- The property keeps the nullability of the type argument.
- The wrapper never gets a schema in `components.schemas`, and its members do not appear.
- The same applies to request bodies, response bodies, nested models and `[FromQuery]` parameters. A wrapped query parameter is never required, even with `[OpenApiSchema(Required = true)]`.
- A marker on a type that is not generic with exactly one type argument reports warning `OPENAPI002` and the type is described as usual.

The library only describes the wire format. The JSON converter of your application reads an omitted property as "not set" and an explicit `null` as "set to null". A generated client may not be able to send an explicit `null` apart from "not set", so check each client generator you use for partial updates.

### Usage Example

```csharp
[OpenApiValueWrapper]
public readonly struct Patch<T>
{
    public bool IsSet { get; }
    public T Value { get; }
}

public class UpdateOrder
{
    public Patch<string?> Note { get; init; }
    public Patch<int> Quantity { get; init; }
}
```

The generator matches the attribute by name. A library that defines a wrapper and does not want to depend on this package can declare its own `internal sealed class OpenApiValueWrapperAttribute : Attribute` in any namespace and put it on the wrapper; services that use the library get the same output.

For a type from another assembly, mark it on your assembly with the unbound generic type. The attribute goes before the type declarations of the file; here the shared type is shown in the same file for completeness:

```csharp
using Oproto.Lambda.OpenApi.Attributes;

[assembly: OpenApiValueWrapperType(typeof(Shared.Models.Patch<>))]

namespace Shared.Models
{
    public readonly struct Patch<T>
    {
        public bool IsSet { get; }
        public T Value { get; }
    }
}
```
