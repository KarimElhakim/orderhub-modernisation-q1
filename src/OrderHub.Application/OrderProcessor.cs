using OrderHub.Domain;

namespace OrderHub.Application;

public class OrderProcessor : IOrderProcessor
{
    private readonly ISchoolRepository _schools;
    private readonly IPricingService _pricing;
    private readonly IStockReservationService _stock;
    private readonly IPaymentClient _payments;
    private readonly IConfirmationSender _confirmation;
    private readonly IOrderStore _orderStore;
    private readonly IClock _clock;

    public OrderProcessor(
        ISchoolRepository schools,
        IPricingService pricing,
        IStockReservationService stock,
        IPaymentClient payments,
        IConfirmationSender confirmation,
        IOrderStore orderStore,
        IClock clock)
    {
        _schools = schools;
        _pricing = pricing;
        _stock = stock;
        _payments = payments;
        _confirmation = confirmation;
        _orderStore = orderStore;
        _clock = clock;
    }

    public async Task<OrderResult> ProcessOrderAsync(OrderRequest request, CancellationToken ct = default)
    {
        if (request.SchoolId == Guid.Empty)
            return OrderResult.Failed("School identifier is required.");

        if (!await _schools.ExistsAsync(request.SchoolId, ct))
            return OrderResult.Failed("School not found.");

        if (request.Lines is null || request.Lines.Count == 0)
            return OrderResult.Failed("Order must contain at least one line.");

        if (!string.IsNullOrWhiteSpace(request.IdempotencyKey))
        {
            var existing = await _orderStore.GetByIdempotencyKeyAsync(request.IdempotencyKey, ct);
            if (existing is not null)
                return existing.Status switch
                {
                    OrderStatus.Confirmed => OrderResult.Confirmed(existing.Reference, existing.TotalAmount),
                    _ => OrderResult.Pending(existing.Reference, existing.TotalAmount)
                };
        }

        var pricing = await _pricing.CalculateAsync(request.SchoolId, request.Lines, ct);
        if (!pricing.IsSuccess)
            return OrderResult.Failed(pricing.Error ?? "Pricing calculation failed.");

        var reservedItems = new List<(Guid ProductId, int Quantity)>(request.Lines.Count);

        foreach (var line in request.Lines)
        {
            var ok = await _stock.ReserveAsync(line.ProductId, line.Quantity, ct);
            if (!ok)
            {
                foreach (var item in reservedItems)
                    await _stock.ReleaseAsync(item.ProductId, item.Quantity, ct);

                return OrderResult.Failed($"Insufficient stock for product {line.ProductId}.");
            }

            reservedItems.Add((line.ProductId, line.Quantity));
        }

        var reference = $"ORD-{_clock.UtcNow:yyyyMMdd}-{Guid.NewGuid():N}".ToUpperInvariant();

        var pending = new PendingOrder
        {
            Reference = reference,
            IdempotencyKey = request.IdempotencyKey,
            SchoolId = request.SchoolId,
            TotalAmount = pricing.TotalAmount,
            Lines = pricing.Lines
                .Select(l => new OrderLineConfirmation(l.Sku, l.Quantity, l.LineTotal))
                .ToList()
        };

        await _orderStore.SaveAsync(pending, ct);

        return OrderResult.Pending(reference, pricing.TotalAmount);
    }

    public async Task<OrderResult> ConfirmPaymentAsync(string orderReference, string paymentIntentId, CancellationToken ct = default)
    {
        var order = await _orderStore.GetByReferenceAsync(orderReference, ct);
        if (order is null)
            return OrderResult.Failed("Order not found.");

        if (order.Status != OrderStatus.PendingPayment)
            return OrderResult.Failed($"Order is in state {order.Status} and cannot be confirmed.");

        try
        {
            var paymentConfirmed = await _payments.ConfirmPaymentIntentAsync(paymentIntentId, ct);
            if (!paymentConfirmed)
            {
                order.Fail();
                await _orderStore.UpdateStatusAsync(orderReference, OrderStatus.Failed, ct);
                return OrderResult.Failed("Payment confirmation failed.");
            }
        }
        catch (Exception)
        {
            order.Fail();
            await _orderStore.UpdateStatusAsync(orderReference, OrderStatus.Failed, ct);
            return OrderResult.Failed("Payment gateway unreachable.");
        }

        order.Confirm();
        await _orderStore.UpdateStatusAsync(orderReference, OrderStatus.Confirmed, ct);

        try
        {
            await _confirmation.SendAsync(order.SchoolId, orderReference, order.Lines, ct);
        }
        catch (Exception)
        {
            // Order remains Confirmed — payment is already captured.
            // If the notification service is down, a background job or DLQ
            // handles the retry. This catch prevents a transient email failure
            // from rolling back an otherwise successful order.
        }

        return OrderResult.Confirmed(orderReference, order.TotalAmount);
    }
}
