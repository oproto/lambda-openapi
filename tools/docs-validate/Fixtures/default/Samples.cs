namespace DocsHarness;

// Sample types that documentation snippets may refer to without declaring them.
// Keep this to types that pages treat as "your own code": request and response models and a service.
// Anything that is part of the library must never be declared here.

public class Product
{
    public string Id { get; set; } = "";
    public string Name { get; set; } = "";
    public decimal Price { get; set; }
}

public class CreateProductRequest
{
    public string Name { get; set; } = "";
    public decimal Price { get; set; }
}

public class UpdateProductRequest
{
    public string Name { get; set; } = "";
    public decimal Price { get; set; }
}

public class ProductResponse
{
    public string Id { get; set; } = "";
    public string Name { get; set; } = "";
}

public class ErrorResponse
{
    public string Message { get; set; } = "";
    public string? Code { get; set; }
}

public class Order
{
    public string Id { get; set; } = "";
    public List<OrderItem> Items { get; set; } = new();
}

public class OrderItem
{
    public string ProductId { get; set; } = "";
    public int Quantity { get; set; }
}

// Method names follow what the documentation pages call (_service.GetProduct(id), ...),
// plus the async names the tool's own tests use.
public interface IProductService
{
    Task<Product?> GetProduct(string id);
    Task<IEnumerable<Product>> GetProducts(int limit = 10);
    Task<Product> CreateProduct(CreateProductRequest request);
    Task<Product> UpdateProduct(string id, UpdateProductRequest request);
    Task DeleteProduct(string id);

    Task<Product?> GetAsync(string id);
    Task<IEnumerable<Product>> ListAsync();
}
