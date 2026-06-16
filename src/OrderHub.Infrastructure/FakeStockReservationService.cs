using OrderHub.Domain;

namespace OrderHub.Infrastructure;

public class FakeStockReservationService : IStockReservationService
{
    private readonly Dictionary<Guid, int> _stock = new();
    private readonly Dictionary<Guid, int> _reserved = new();

    public void SetStock(Guid productId, int quantity)
        => _stock[productId] = quantity;

    public Task<StockItem?> CheckAsync(Guid productId, CancellationToken ct = default)
        => Task.FromResult(
            _stock.TryGetValue(productId, out var qty)
                ? new StockItem(productId, qty - _reserved.GetValueOrDefault(productId))
                : null);

    public Task<bool> ReserveAsync(Guid productId, int quantity, CancellationToken ct = default)
    {
        var available = _stock.GetValueOrDefault(productId) - _reserved.GetValueOrDefault(productId);
        if (available < quantity)
            return Task.FromResult(false);

        _reserved[productId] = _reserved.GetValueOrDefault(productId) + quantity;
        return Task.FromResult(true);
    }

    public Task ReleaseAsync(Guid productId, int quantity, CancellationToken ct = default)
    {
        var current = _reserved.GetValueOrDefault(productId);
        _reserved[productId] = Math.Max(0, current - quantity);
        return Task.CompletedTask;
    }
}
