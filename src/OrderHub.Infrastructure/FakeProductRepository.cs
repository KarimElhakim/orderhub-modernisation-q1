using OrderHub.Domain;

namespace OrderHub.Infrastructure;

public class FakeProductRepository : IProductRepository
{
    private readonly Dictionary<Guid, (decimal Price, string Sku)> _products = new();

    public void SetPrice(Guid productId, decimal price, string sku)
        => _products[productId] = (price, sku);

    public Task<ProductPrice?> GetPriceAsync(Guid productId, CancellationToken ct = default)
        => Task.FromResult(
            _products.TryGetValue(productId, out var p)
                ? new ProductPrice(productId, p.Price, p.Sku)
                : null);
}
