using OrderHub.Domain;

namespace OrderHub.Infrastructure;

public class FakeConfirmationSender : IConfirmationSender
{
    public bool ShouldFail { get; set; }
    public List<(Guid SchoolId, string Reference)> Sent { get; } = new();

    public Task<bool> SendAsync(Guid schoolId, string orderReference, IReadOnlyList<OrderLineConfirmation> lines, CancellationToken ct = default)
    {
        if (ShouldFail)
            throw new InvalidOperationException("Email service unavailable.");

        Sent.Add((schoolId, orderReference));
        return Task.FromResult(true);
    }
}
