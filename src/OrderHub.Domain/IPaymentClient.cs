namespace OrderHub.Domain;

public class PaymentIntent
{
    public string Id { get; }
    public string Status { get; }

    public PaymentIntent(string id, string status)
    {
        Id = id;
        Status = status;
    }
}

public interface IPaymentClient
{
    Task<PaymentIntent> CreateIntentAsync(decimal amount, string reference, CancellationToken ct = default);
    Task<bool> ConfirmPaymentIntentAsync(string paymentIntentId, CancellationToken ct = default);
}
