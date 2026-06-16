using System.Collections.Concurrent;
using OrderHub.Domain;

namespace OrderHub.Infrastructure;

public class FakeOrderStore : IOrderStore
{
    private readonly ConcurrentDictionary<string, PendingOrder> _orders = new();

    public Task SaveAsync(PendingOrder order, CancellationToken ct = default)
    {
        _orders[order.Reference] = order;
        return Task.CompletedTask;
    }

    public Task<PendingOrder?> GetByReferenceAsync(string reference, CancellationToken ct = default)
        => Task.FromResult(_orders.GetValueOrDefault(reference));

    public Task<PendingOrder?> GetByIdempotencyKeyAsync(string idempotencyKey, CancellationToken ct = default)
        => Task.FromResult(_orders.Values.FirstOrDefault(o => o.IdempotencyKey == idempotencyKey));

    public Task UpdateStatusAsync(string reference, OrderStatus status, CancellationToken ct = default)
    {
        if (_orders.TryGetValue(reference, out var order))
        {
            switch (status)
            {
                case OrderStatus.Confirmed: order.Confirm(); break;
                case OrderStatus.Failed: order.Fail(); break;
                default: throw new NotSupportedException($"Order cannot transition to {status}.");
            }
        }
        return Task.CompletedTask;
    }
}
