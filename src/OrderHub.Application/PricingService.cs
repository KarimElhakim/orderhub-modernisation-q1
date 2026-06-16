using OrderHub.Domain;

namespace OrderHub.Application;

public class PricingService : IPricingService
{
    private readonly ISchoolRepository _schools;
    private readonly IProductRepository _products;

    private static readonly decimal GoldDiscount = 0.15m;
    private static readonly decimal SilverDiscount = 0.08m;
    private static readonly decimal EmbroideryShortCharge = 4.50m;
    private static readonly decimal EmbroideryLongCharge = 8.00m;
    private static readonly int ShortEmbroideryMaxLength = 3;

    public PricingService(ISchoolRepository schools, IProductRepository products)
    {
        _schools = schools;
        _products = products;
    }

    public async Task<PricingResult> CalculateAsync(
        Guid schoolId,
        IReadOnlyList<OrderLineRequest> lines,
        CancellationToken ct = default)
    {
        if (lines is null)
            return PricingResult.Failed("Order lines must not be null.");

        var tier = await _schools.GetTierAsync(schoolId, ct);
        var discount = tier switch
        {
            SchoolTier.Gold => GoldDiscount,
            SchoolTier.Silver => SilverDiscount,
            _ => 0m
        };

        var calculatedLines = new List<CalculatedLine>(lines.Count);

        foreach (var line in lines)
        {
            var price = await _products.GetPriceAsync(line.ProductId, ct);
            if (price is null)
                return PricingResult.Failed($"Product {line.ProductId} not found.");

            var unitDiscountedPrice = price.UnitPrice * (1m - discount);

            var embroideryCharge = string.IsNullOrEmpty(line.EmbroideryText)
                ? 0m
                : line.EmbroideryText.Length <= ShortEmbroideryMaxLength
                    ? EmbroideryShortCharge
                    : EmbroideryLongCharge;

            var lineTotal = (unitDiscountedPrice + embroideryCharge) * line.Quantity;

            calculatedLines.Add(new CalculatedLine(
                line.ProductId,
                price.Sku,
                line.Quantity,
                price.UnitPrice,
                unitDiscountedPrice,
                discount,
                embroideryCharge,
                lineTotal));
        }

        var total = calculatedLines.Sum(l => l.LineTotal);
        return PricingResult.Succeeded(total, calculatedLines);
    }
}
