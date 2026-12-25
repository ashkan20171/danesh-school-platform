# Phase 19 — Enterprise Billing, Revenue Analytics & Compliance

## Scope
- Platform-level MRR/ARR normalized from active subscriptions, grouped by currency.
- 30-day paid invoice, completed refund, churn and open dispute indicators.
- Platform invoice register with tenant and payment state.
- Renewal invoice creation from verified Stripe `invoice.payment_succeeded` events, with provider invoice ID idempotency and reconciliation against a pending checkout invoice.
- Refund request workflow: Requested → Approved → Completed or Rejected.
- Dispute register with provider reference and evidence due date.
- All cross-tenant finance operations are PlatformAdmin-only and explicitly bypass tenant query filters only in this controller.

## API
- `GET /api/saas/platform/finance/overview`
- `GET /api/saas/platform/finance/invoices?take=100`
- `GET /api/saas/platform/finance/refunds`
- `POST /api/saas/platform/finance/invoices/{invoiceId}/refund-requests`
- `PATCH /api/saas/platform/finance/refunds/{refundId}/resolve`
- `GET /api/saas/platform/finance/disputes`
- `POST /api/saas/platform/finance/reports/invoices` (Stimulsoft React Viewer report initialization)
- `POST /api/saas/platform/finance/disputes`

## Important accounting semantics
- MRR/ARR are reported separately per currency. Do not aggregate EUR, USD and IRR into a single total without a dated FX-rate source.
- `netCashCollectedLast30Days` is a simplified aggregate and currently assumes a single currency; use the currency-grouped paid/refund arrays for actual reconciliation. It is not a statutory accounting ledger.
- Churn is a preliminary operational indicator based on subscription status changes in the previous 30 days, not a cohort-based revenue churn calculation.
- Refund completion requires a provider refund reference. This workflow records reconciliation; it does not itself call Stripe or move money.
- Disputes can be registered for tracking; automated Stripe dispute webhook synchronization and evidence submission are not included yet.
- Stripe `invoice.payment_failed` now opens a seven-day grace period. Core create operations remain available during that grace period and are blocked after it expires; successful payment clears the grace deadline. Read-only access is not globally suspended.
- API-boundary quota enforcement is active for core create operations: `POST /api/students`, `POST /api/users`, and `POST /api/tenant/branches`. Requests are rejected with HTTP 402 when no active subscription/trial exists and HTTP 409 when the corresponding plan limit is reached. Other resource creation endpoints still need to be connected to the same quota policy.
- Tax fields already present on subscription invoices are retained. Tax determination, VAT validation, e-invoicing, retention rules and statutory invoice numbering must be reviewed for each seller jurisdiction before production use.
- Stimulsoft remains the reporting engine for the product. A finance data endpoint is provided; jurisdiction-specific invoice PDF templates and legal invoice output require configuration and validation before being treated as compliant documents.

## Database upgrade
For an existing Phase 18 database, back up SQL Server and run `database/phase19-migration.sql` once. For a fresh database created from the current EF model, do not run the migration again.
