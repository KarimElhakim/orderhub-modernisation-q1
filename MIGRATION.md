# Migration Strategy

## Strangler Fig + Adapter

Replace the 1,800-line legacy `OrderProcessor` without taking the existing system offline.

**Step 1: Define the target contract.** `IOrderProcessor` in `OrderHub.Application` exposes `ProcessOrderAsync` and `ConfirmPaymentAsync` with strongly typed `OrderRequest`/`OrderResult`.

**Step 2: Deploy alongside the legacy app.** The .NET 8 service runs independently. The existing WebForms/ASMX app continues serving requests.

**Step 3: Write a legacy adapter.** A thin `LegacyOrderProcessorAdapter` lives in the legacy app. It maps old string parameters to `OrderRequest`, calls `IOrderProcessor`, and maps `OrderResult` back to the legacy `"OK:..."`/`"FAIL:..."` format. No other legacy code changes.

**Step 4: Route traffic gradually.** Route schools one at a time through the adapter. Rollback by routing traffic back to the legacy processor. Both systems share the same database, so no data migration is needed.

**Step 5: Test before cutover.** Run characterisation tests against the legacy processor for each school. Verify pricing, embroidery charges, stock behaviour, and order results match exactly before enabling the adapter.

## Leadership Risk

The legacy class contains school-specific pricing overrides that are not documented and not captured in the Gold/Silver tier model. Replacing behaviour without golden-master tests risks pricing mismatches during the August peak window. Run characterisation tests for every school before cutover.
