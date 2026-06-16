namespace OrderHub.Domain;

public class StockItem
{
    public Guid ProductId { get; }
    public int AvailableQuantity { get; }

    public StockItem(Guid productId, int availableQuantity)
    {
        ProductId = productId;
        AvailableQuantity = availableQuantity;
    }
}

public interface IStockReservationService
{
    Task<StockItem?> CheckAsync(Guid productId, CancellationToken ct = default);
    Task<bool> ReserveAsync(Guid productId, int quantity, CancellationToken ct = default);
    Task ReleaseAsync(Guid productId, int quantity, CancellationToken ct = default);
}
