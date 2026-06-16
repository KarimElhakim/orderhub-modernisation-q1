using OrderHub.Application;
using OrderHub.Domain;
using OrderHub.Infrastructure;

namespace OrderHub.Tests;

public class PricingServiceTests
{
    private static readonly Guid SchoolId = Guid.NewGuid();
    private static readonly Guid BlazerId = Guid.NewGuid();
    private static readonly Guid TrousersId = Guid.NewGuid();

    private FakeSchoolRepository BuildSchools(SchoolTier tier)
    {
        var repo = new FakeSchoolRepository();
        repo.AddSchool(SchoolId, tier);
        return repo;
    }

    private FakeProductRepository BuildProducts()
    {
        var repo = new FakeProductRepository();
        repo.SetPrice(BlazerId, 45.00m, "BLZ-001");
        repo.SetPrice(TrousersId, 25.00m, "TRS-001");
        return repo;
    }

    [Fact]
    public async Task Gold_tier_15_percent_discount_with_embroidery_short_charge()
    {
        var schools = BuildSchools(SchoolTier.Gold);
        var products = BuildProducts();
        var sut = new PricingService(schools, products);

        var lines = new List<OrderLineRequest>
        {
            new() { ProductId = BlazerId, Quantity = 2, EmbroideryText = "ABC" }
        };

        var result = await sut.CalculateAsync(SchoolId, lines);

        var line = result.Lines.Single();
        Assert.Equal("BLZ-001", line.Sku);
        Assert.Equal(45.00m, line.UnitBasePrice);
        Assert.Equal(38.25m, line.UnitDiscountedPrice);
        Assert.Equal(0.15m, line.DiscountRate);
        Assert.Equal(4.50m, line.EmbroideryCharge);
        Assert.Equal(85.50m, line.LineTotal);
        Assert.Equal(85.50m, result.TotalAmount);
    }

    [Fact]
    public async Task Silver_tier_8_percent_discount_with_long_embroidery()
    {
        var schools = BuildSchools(SchoolTier.Silver);
        var products = BuildProducts();
        var sut = new PricingService(schools, products);

        var lines = new List<OrderLineRequest>
        {
            new() { ProductId = TrousersId, Quantity = 3, EmbroideryText = "ABCD" }
        };

        var result = await sut.CalculateAsync(SchoolId, lines);

        var line = result.Lines.Single();
        Assert.Equal(25.00m, line.UnitBasePrice);
        Assert.Equal(23.00m, line.UnitDiscountedPrice);
        Assert.Equal(0.08m, line.DiscountRate);
        Assert.Equal(8.00m, line.EmbroideryCharge);
        Assert.Equal(93.00m, line.LineTotal);
        Assert.Equal(93.00m, result.TotalAmount);
    }

    [Fact]
    public async Task No_tier_no_embroidery_no_charge()
    {
        var schools = BuildSchools(SchoolTier.None);
        var products = BuildProducts();
        var sut = new PricingService(schools, products);

        var lines = new List<OrderLineRequest>
        {
            new() { ProductId = BlazerId, Quantity = 1, EmbroideryText = null }
        };

        var result = await sut.CalculateAsync(SchoolId, lines);

        var line = result.Lines.Single();
        Assert.Equal(45.00m, line.UnitBasePrice);
        Assert.Equal(45.00m, line.UnitDiscountedPrice);
        Assert.Equal(0m, line.DiscountRate);
        Assert.Equal(0m, line.EmbroideryCharge);
        Assert.Equal(45.00m, line.LineTotal);
        Assert.Equal(45.00m, result.TotalAmount);
    }

    [Fact]
    public async Task Empty_embroidery_string_no_charge()
    {
        var schools = BuildSchools(SchoolTier.Gold);
        var products = BuildProducts();
        var sut = new PricingService(schools, products);

        var lines = new List<OrderLineRequest>
        {
            new() { ProductId = BlazerId, Quantity = 1, EmbroideryText = "" }
        };

        var result = await sut.CalculateAsync(SchoolId, lines);

        Assert.Equal(0m, result.Lines.Single().EmbroideryCharge);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public async Task Null_or_empty_embroidery_incurs_no_charge(string? embroidery)
    {
        var schools = BuildSchools(SchoolTier.Gold);
        var products = BuildProducts();
        var sut = new PricingService(schools, products);

        var lines = new List<OrderLineRequest>
        {
            new() { ProductId = BlazerId, Quantity = 1, EmbroideryText = embroidery }
        };

        var result = await sut.CalculateAsync(SchoolId, lines);

        Assert.Equal(0m, result.Lines.Single().EmbroideryCharge);
    }

    [Fact]
    public async Task Boundary_embroidery_length_three_is_short_charge()
    {
        var schools = BuildSchools(SchoolTier.None);
        var products = BuildProducts();
        var sut = new PricingService(schools, products);

        var lines = new List<OrderLineRequest>
        {
            new() { ProductId = BlazerId, Quantity = 1, EmbroideryText = "ABC" } // length exactly 3
        };

        var result = await sut.CalculateAsync(SchoolId, lines);

        Assert.Equal(4.50m, result.Lines.Single().EmbroideryCharge);
    }

    [Fact]
    public async Task Missing_product_returns_failure()
    {
        var schools = BuildSchools(SchoolTier.None);
        var products = new FakeProductRepository();
        var sut = new PricingService(schools, products);

        var lines = new List<OrderLineRequest>
        {
            new() { ProductId = Guid.NewGuid(), Quantity = 1 }
        };

        var result = await sut.CalculateAsync(SchoolId, lines);

        Assert.False(result.IsSuccess);
        Assert.Contains("not found", result.Error);
    }

    [Fact]
    public async Task Null_lines_returns_failure()
    {
        var schools = BuildSchools(SchoolTier.None);
        var products = BuildProducts();
        var sut = new PricingService(schools, products);

        var result = await sut.CalculateAsync(SchoolId, null!);

        Assert.False(result.IsSuccess);
    }

    [Fact]
    public async Task Multi_line_correct_total()
    {
        var schools = BuildSchools(SchoolTier.Silver);
        var products = BuildProducts();
        var sut = new PricingService(schools, products);

        var lines = new List<OrderLineRequest>
        {
            new() { ProductId = BlazerId, Quantity = 2, EmbroideryText = "AB" },
            new() { ProductId = TrousersId, Quantity = 5, EmbroideryText = "ABCDE" }
        };

        var result = await sut.CalculateAsync(SchoolId, lines);

        Assert.Equal(91.80m, result.Lines[0].LineTotal);
        Assert.Equal(155.00m, result.Lines[1].LineTotal);
        Assert.Equal(246.80m, result.TotalAmount);
    }
}
