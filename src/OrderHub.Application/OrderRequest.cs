namespace OrderHub.Application;

public class OrderRequest
{
    public Guid SchoolId { get; init; }
    public string? IdempotencyKey { get; init; }
    public IReadOnlyList<OrderLineRequest> Lines { get; init; } = Array.Empty<OrderLineRequest>();
}

public class OrderLineRequest
{
    public Guid ProductId { get; init; }
    public int Quantity { get; init; }
    public string? EmbroideryText { get; init; }
}
