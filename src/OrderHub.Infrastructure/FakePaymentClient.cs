using OrderHub.Domain;

namespace OrderHub.Infrastructure;

public class FakePaymentClient : IPaymentClient
{
    public bool ShouldFail { get; set; }

    public Task<PaymentIntent> CreateIntentAsync(decimal amount, string reference, CancellationToken ct = default)
    {
        if (ShouldFail)
            throw new InvalidOperationException("Payment gateway unavailable.");

        return Task.FromResult(new PaymentIntent($"pi_{Guid.NewGuid():N}", "succeeded"));
    }

    public Task<bool> ConfirmPaymentIntentAsync(string paymentIntentId, CancellationToken ct = default)
    {
        if (ShouldFail)
            return Task.FromResult(false);

        return Task.FromResult(true);
    }
}
