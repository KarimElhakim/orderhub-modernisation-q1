using OrderHub.Domain;

namespace OrderHub.Application;

public interface IPricingService
{
    Task<PricingResult> CalculateAsync(
        Guid schoolId,
        IReadOnlyList<OrderLineRequest> lines,
        CancellationToken ct = default);
}

public class PricingResult
{
    public bool IsSuccess { get; }
    public string? Error { get; }
    public decimal TotalAmount { get; }
    public IReadOnlyList<CalculatedLine> Lines { get; }

    private PricingResult(bool isSuccess, string? error, decimal totalAmount, IReadOnlyList<CalculatedLine> lines)
    {
        IsSuccess = isSuccess;
        Error = error;
        TotalAmount = totalAmount;
        Lines = lines;
    }

    public static PricingResult Succeeded(decimal totalAmount, IReadOnlyList<CalculatedLine> lines) =>
        new(true, null, totalAmount, lines);

    public static PricingResult Failed(string error) =>
        new(false, error, 0m, Array.Empty<CalculatedLine>());
}

public class CalculatedLine
{
    public Guid ProductId { get; }
    public string Sku { get; }
    public int Quantity { get; }
    public decimal UnitBasePrice { get; }
    public decimal UnitDiscountedPrice { get; }
    public decimal DiscountRate { get; }
    public decimal EmbroideryCharge { get; }
    public decimal LineTotal { get; }

    public CalculatedLine(
        Guid productId,
        string sku,
        int quantity,
        decimal unitBasePrice,
        decimal unitDiscountedPrice,
        decimal discountRate,
        decimal embroideryCharge,
        decimal lineTotal)
    {
        ProductId = productId;
        Sku = sku;
        Quantity = quantity;
        UnitBasePrice = unitBasePrice;
        UnitDiscountedPrice = unitDiscountedPrice;
        DiscountRate = discountRate;
        EmbroideryCharge = embroideryCharge;
        LineTotal = lineTotal;
    }
}
