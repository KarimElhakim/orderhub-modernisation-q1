# OrderHub - Legacy Order Processor Modernisation

.NET 8 replacement for the legacy `OrderProcessor` (1,800-line ASMX/Razor class).

## Build

```bash
dotnet restore
dotnet build
```

## Run Tests

```bash
dotnet test
```

## Architecture

```
src/
  OrderHub.Domain/      Interfaces, enums, result types. Zero external dependencies.
  OrderHub.Application/ Orchestration: OrderProcessor, PricingService, DTOs.
  OrderHub.Infrastructure/  Fake implementations for testing, DI config.
tests/
  OrderHub.Tests/       xUnit tests for pricing rules and full order flow.
```

### Patterns

- Clean Architecture: dependency arrows point inward.
- Ports and Adapters: interfaces in Domain, implementations in Infrastructure.
- Dependency Injection: all services injected, no service locator.
- Strongly typed results: `OrderResult` replaces `"FAIL: payment"` strings.
- Async/await: every public method is `async Task`. No `.Result` or `Wait()`.
- Adapter-ready seam: `IOrderProcessor` exposes a clean contract. Legacy WebForms can call it through a thin adapter.

### Business rules

- School lookup and tier pricing (Gold = 15% off, Silver = 8% off).
- Embroidery charges (empty = £0, length up to 3 = £4.50, longer = £8.00).
- Stock reservation with rollback on partial failure.
- Payment intent creation (async: order returns `PendingPayment` immediately).
- Payment confirmation via webhook (`ConfirmPaymentAsync`).
- Confirmation email send (failure does not roll back the order).

### Assumptions

- Embroidery charge is per item, added to the unit price before multiplying by quantity.
- Tier pricing applies to the school, not per product.
- Stock reservation is synchronous for this migration phase.
- Payment is eventually consistent. `ProcessOrderAsync` never blocks on the gateway.
- Confirmation email failure does not roll back payment or order status.

### Production next steps

1. Replace fakes: SQL Server repositories, Stripe via `IHttpClientFactory`, Azure Service Bus for confirmations.
2. Add stock reservation TTL.
3. Queue confirmation sends via an outbox pattern instead of inline.
4. Add structured logging and OpenTelemetry across service boundaries.
5. Batch-load product prices if order sizes grow.
6. Persist idempotency keys with a unique constraint and expiry policy.
