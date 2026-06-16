namespace OrderHub.Domain;

public class OrderResult
{
    public bool IsSuccess { get; }
    public OrderStatus Status { get; }
    public string? OrderReference { get; }
    public decimal TotalAmount { get; }
    public IReadOnlyList<string> Errors { get; }

    private OrderResult(bool isSuccess, OrderStatus status, string? orderReference, decimal totalAmount, IReadOnlyList<string> errors)
    {
        IsSuccess = isSuccess;
        Status = status;
        OrderReference = orderReference;
        TotalAmount = totalAmount;
        Errors = errors;
    }

    public static OrderResult Pending(string orderReference, decimal totalAmount) =>
        new(true, OrderStatus.PendingPayment, orderReference, totalAmount, Array.Empty<string>());

    public static OrderResult Confirmed(string orderReference, decimal totalAmount) =>
        new(true, OrderStatus.Confirmed, orderReference, totalAmount, Array.Empty<string>());

    public static OrderResult Failed(string error) =>
        new(false, OrderStatus.Failed, null, 0m, new[] { error });

    public static OrderResult Failed(IReadOnlyList<string> errors) =>
        new(false, OrderStatus.Failed, null, 0m, errors);
}
