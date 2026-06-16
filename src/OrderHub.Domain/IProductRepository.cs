namespace OrderHub.Domain;

public class ProductPrice
{
    public Guid ProductId { get; }
    public decimal UnitPrice { get; }
    public string Sku { get; }

    public ProductPrice(Guid productId, decimal unitPrice, string sku)
    {
        ProductId = productId;
        UnitPrice = unitPrice;
        Sku = sku;
    }
}

public interface IProductRepository
{
    Task<ProductPrice?> GetPriceAsync(Guid productId, CancellationToken ct = default);
}
