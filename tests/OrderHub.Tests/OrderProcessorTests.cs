using OrderHub.Application;
using OrderHub.Domain;
using OrderHub.Infrastructure;

namespace OrderHub.Tests;

public class OrderProcessorTests
{
    private static readonly Guid SchoolId = Guid.NewGuid();
    private static readonly Guid ProductId = Guid.NewGuid();

    private (OrderProcessor Processor, FakeConfirmationSender Confirmation, FakePaymentClient Payments, FakeStockReservationService Stock) BuildProcessor(
        SchoolTier tier = SchoolTier.Gold,
        int stock = 10,
        bool confirmationFails = false,
        bool paymentFails = false)
    {
        var schools = new FakeSchoolRepository();
        schools.AddSchool(SchoolId, tier);

        var products = new FakeProductRepository();
        products.SetPrice(ProductId, 50.00m, "PRD-001");

        var stockService = new FakeStockReservationService();
        stockService.SetStock(ProductId, stock);

        var payments = new FakePaymentClient { ShouldFail = paymentFails };
        var confirmation = new FakeConfirmationSender { ShouldFail = confirmationFails };
        var clock = new SystemClock();
        var orderStore = new FakeOrderStore();

        var pricing = new PricingService(schools, products);

        var processor = new OrderProcessor(schools, pricing, stockService, payments, confirmation, orderStore, clock);
        return (processor, confirmation, payments, stockService);
    }

    [Fact]
    public async Task Full_flow_success()
    {
        var (sut, _, _, _) = BuildProcessor();
        var request = new OrderRequest
        {
            SchoolId = SchoolId,
            Lines = new List<OrderLineRequest>
            {
                new() { ProductId = ProductId, Quantity = 2, EmbroideryText = "ABC" }
            }
        };

        var pending = await sut.ProcessOrderAsync(request);

        Assert.True(pending.IsSuccess);
        Assert.Equal(OrderStatus.PendingPayment, pending.Status);
        Assert.StartsWith("ORD-", pending.OrderReference);
        Assert.Equal(94.00m, pending.TotalAmount);

        var confirmed = await sut.ConfirmPaymentAsync(pending.OrderReference!, "pi_test");

        Assert.True(confirmed.IsSuccess);
        Assert.Equal(OrderStatus.Confirmed, confirmed.Status);
    }

    [Fact]
    public async Task Unknown_school_returns_failure()
    {
        var (sut, _, _, _) = BuildProcessor();
        var request = new OrderRequest
        {
            SchoolId = Guid.NewGuid(),
            Lines = new List<OrderLineRequest>
            {
                new() { ProductId = ProductId, Quantity = 1 }
            }
        };

        var result = await sut.ProcessOrderAsync(request);

        Assert.False(result.IsSuccess);
        Assert.Contains(result.Errors, e => e.StartsWith("School not found"));
    }

    [Fact]
    public async Task Empty_school_id_returns_validation_failure()
    {
        var (sut, _, _, _) = BuildProcessor();
        var request = new OrderRequest
        {
            SchoolId = Guid.Empty,
            Lines = new List<OrderLineRequest>
            {
                new() { ProductId = ProductId, Quantity = 1 }
            }
        };

        var result = await sut.ProcessOrderAsync(request);

        Assert.False(result.IsSuccess);
        Assert.Contains(result.Errors, e => e.StartsWith("School identifier is required"));
    }

    [Fact]
    public async Task Insufficient_stock_returns_failure()
    {
        var (sut, _, _, _) = BuildProcessor(stock: 1);
        var request = new OrderRequest
        {
            SchoolId = SchoolId,
            Lines = new List<OrderLineRequest>
            {
                new() { ProductId = ProductId, Quantity = 5 }
            }
        };

        var result = await sut.ProcessOrderAsync(request);

        Assert.False(result.IsSuccess);
        Assert.Contains(result.Errors, e => e.StartsWith("Insufficient stock"));
    }

    [Fact]
    public async Task Empty_lines_returns_failure()
    {
        var (sut, _, _, _) = BuildProcessor();
        var request = new OrderRequest
        {
            SchoolId = SchoolId,
            Lines = new List<OrderLineRequest>()
        };

        var result = await sut.ProcessOrderAsync(request);

        Assert.False(result.IsSuccess);
    }

    [Fact]
    public async Task ConfirmPayment_fails_for_unknown_order()
    {
        var (sut, _, _, _) = BuildProcessor();
        var result = await sut.ConfirmPaymentAsync("ORD-NONEXISTENT", "pi_test");

        Assert.False(result.IsSuccess);
        Assert.Contains(result.Errors, e => e.StartsWith("Order not found"));
    }

    [Fact]
    public async Task ConfirmPayment_fails_when_order_already_confirmed()
    {
        var (sut, _, _, _) = BuildProcessor();
        var pending = await sut.ProcessOrderAsync(new OrderRequest
        {
            SchoolId = SchoolId,
            Lines = new List<OrderLineRequest>
            {
                new() { ProductId = ProductId, Quantity = 1 }
            }
        });

        await sut.ConfirmPaymentAsync(pending.OrderReference!, "pi_test");

        var second = await sut.ConfirmPaymentAsync(pending.OrderReference!, "pi_test");

        Assert.False(second.IsSuccess);
    }

    [Fact]
    public async Task ConfirmPayment_fails_when_payment_declined()
    {
        var (sut, _, _, _) = BuildProcessor(paymentFails: true);
        var pending = await sut.ProcessOrderAsync(new OrderRequest
        {
            SchoolId = SchoolId,
            Lines = new List<OrderLineRequest>
            {
                new() { ProductId = ProductId, Quantity = 1 }
            }
        });

        var result = await sut.ConfirmPaymentAsync(pending.OrderReference!, "pi_declined");

        Assert.False(result.IsSuccess);
    }

    [Fact]
    public async Task ConfirmPayment_sends_confirmation_email()
    {
        var (sut, confirmation, _, _) = BuildProcessor();
        var request = new OrderRequest
        {
            SchoolId = SchoolId,
            Lines = new List<OrderLineRequest>
            {
                new() { ProductId = ProductId, Quantity = 2, EmbroideryText = "ABC" }
            }
        };

        var pending = await sut.ProcessOrderAsync(request);
        await sut.ConfirmPaymentAsync(pending.OrderReference!, "pi_test");

        Assert.Contains(confirmation.Sent, s => s.Reference == pending.OrderReference);
    }

    [Fact]
    public async Task Confirmation_failure_does_not_roll_back_payment()
    {
        var (sut, _, _, _) = BuildProcessor(confirmationFails: true);
        var pending = await sut.ProcessOrderAsync(new OrderRequest
        {
            SchoolId = SchoolId,
            Lines = new List<OrderLineRequest>
            {
                new() { ProductId = ProductId, Quantity = 1 }
            }
        });

        var result = await sut.ConfirmPaymentAsync(pending.OrderReference!, "pi_test");

        Assert.True(result.IsSuccess);
        Assert.Equal(OrderStatus.Confirmed, result.Status);
    }

    [Fact]
    public async Task Same_idempotency_key_returns_same_order_reference()
    {
        var (sut, _, _, _) = BuildProcessor();
        var request = new OrderRequest
        {
            SchoolId = SchoolId,
            IdempotencyKey = "IDEM-001",
            Lines = new List<OrderLineRequest>
            {
                new() { ProductId = ProductId, Quantity = 1 }
            }
        };

        var first = await sut.ProcessOrderAsync(request);
        var second = await sut.ProcessOrderAsync(request);

        Assert.True(first.IsSuccess);
        Assert.True(second.IsSuccess);
        Assert.Equal(first.OrderReference, second.OrderReference);
    }

    [Fact]
    public async Task Same_idempotency_key_does_not_reserve_stock_twice()
    {
        var (sut, _, _, stock) = BuildProcessor(stock: 2);
        var request = new OrderRequest
        {
            SchoolId = SchoolId,
            IdempotencyKey = "IDEM-002",
            Lines = new List<OrderLineRequest>
            {
                new() { ProductId = ProductId, Quantity = 1 }
            }
        };

        var first = await sut.ProcessOrderAsync(request);
        Assert.True(first.IsSuccess);

        // Second call should hit the idempotency guard, not reserve again
        var second = await sut.ProcessOrderAsync(request);
        Assert.True(second.IsSuccess);

        // Verify we can still create a fresh order (stock was only reserved once)
        var fresh = await sut.ProcessOrderAsync(new OrderRequest
        {
            SchoolId = SchoolId,
            Lines = new List<OrderLineRequest>
            {
                new() { ProductId = ProductId, Quantity = 1 }
            }
        });
        Assert.True(fresh.IsSuccess);
    }

    [Fact]
    public async Task Different_idempotency_keys_create_separate_orders()
    {
        var (sut, _, _, _) = BuildProcessor(stock: 10);
        var requestA = new OrderRequest
        {
            SchoolId = SchoolId,
            IdempotencyKey = "IDEM-A",
            Lines = new List<OrderLineRequest>
            {
                new() { ProductId = ProductId, Quantity = 1 }
            }
        };
        var requestB = new OrderRequest
        {
            SchoolId = SchoolId,
            IdempotencyKey = "IDEM-B",
            Lines = new List<OrderLineRequest>
            {
                new() { ProductId = ProductId, Quantity = 1 }
            }
        };

        var resultA = await sut.ProcessOrderAsync(requestA);
        var resultB = await sut.ProcessOrderAsync(requestB);

        Assert.True(resultA.IsSuccess);
        Assert.True(resultB.IsSuccess);
        Assert.NotEqual(resultA.OrderReference, resultB.OrderReference);
    }

    [Fact]
    public async Task Missing_idempotency_key_creates_new_order_each_time()
    {
        var (sut, _, _, _) = BuildProcessor(stock: 10);
        var request = new OrderRequest
        {
            SchoolId = SchoolId,
            Lines = new List<OrderLineRequest>
            {
                new() { ProductId = ProductId, Quantity = 1 }
            }
        };

        var first = await sut.ProcessOrderAsync(request);
        var second = await sut.ProcessOrderAsync(request);

        Assert.True(first.IsSuccess);
        Assert.True(second.IsSuccess);
        Assert.NotEqual(first.OrderReference, second.OrderReference);
    }
}
