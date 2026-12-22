namespace DocsHarness;

/// <summary>
/// Members a docs snippet may use without declaring them. Snippet wrapper classes derive from this class, so a
/// snippet's own locals and members shadow these fields. The values are never executed.
/// </summary>
public abstract class PreludeBase
{
    /// <summary>The injected service most function examples call.</summary>
    protected static IProductService _service = null!;
    protected static IProductService _productService = null!;
}
