namespace OrderHub.Domain;

public interface IOrderStore
{
    Task SaveAsync(PendingOrder order, CancellationToken ct = default);
    Task<PendingOrder?> GetByReferenceAsync(string reference, CancellationToken ct = default);
    Task<PendingOrder?> GetByIdempotencyKeyAsync(string idempotencyKey, CancellationToken ct = default);
    Task UpdateStatusAsync(string reference, OrderStatus status, CancellationToken ct = default);
}
