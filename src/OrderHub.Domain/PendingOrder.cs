namespace OrderHub.Domain;

public class PendingOrder
{
    private OrderStatus _status = OrderStatus.PendingPayment;

    public string Reference { get; init; } = string.Empty;
    public string? IdempotencyKey { get; init; }
    public Guid SchoolId { get; init; }
    public decimal TotalAmount { get; init; }
    public IReadOnlyList<OrderLineConfirmation> Lines { get; init; } = Array.Empty<OrderLineConfirmation>();
    public OrderStatus Status => _status;

    public void Confirm() => _status = OrderStatus.Confirmed;
    public void Fail() => _status = OrderStatus.Failed;
}
