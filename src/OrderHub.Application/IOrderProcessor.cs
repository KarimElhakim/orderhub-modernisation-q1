using OrderHub.Domain;

namespace OrderHub.Application;

public interface IOrderProcessor
{
    Task<OrderResult> ProcessOrderAsync(OrderRequest request, CancellationToken ct = default);
    Task<OrderResult> ConfirmPaymentAsync(string orderReference, string paymentIntentId, CancellationToken ct = default);
}
