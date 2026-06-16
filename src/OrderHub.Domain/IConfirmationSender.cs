namespace OrderHub.Domain;

public interface IConfirmationSender
{
    Task<bool> SendAsync(Guid schoolId, string orderReference, IReadOnlyList<OrderLineConfirmation> lines, CancellationToken ct = default);
}
