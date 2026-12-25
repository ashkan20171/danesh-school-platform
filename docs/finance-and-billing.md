# Phase 5 — Fees, invoices and payment ledger

Phase 5 introduces a school-fee ledger on ASP.NET Core + SQL Server, with a React administration workspace and student/parent invoice visibility.

## Scope

- Issue invoices for an active student with one or more itemized fee lines (API supports up to 50 lines; current UI creates a single line per invoice).
- Invoice number, issue/due dates, notes, currency and line quantities/unit prices.
- Supported currencies: EUR, USD and IRR. Financial totals are grouped by currency and are never added across currencies.
- Record partial or full payments using Cash, BankTransfer, Card or Other, with a mandatory receipt/reference value.
- Reject overpayments, payments against cancelled invoices, and cancellation of invoices with confirmed payments.
- Derive invoice display status as Issued, PartiallyPaid, Paid or Overdue; cancelled invoices remain Cancelled.
- Student and parent invoice listing is relationship-scoped on the API. Parents only see invoices for linked children; students only see their own invoices.
- Stimulsoft `fees` report contains invoice-level totals, paid amounts and balances and uses the existing report-session authorization flow.

## Database upgrade

For an existing Phase 2/3/4 database, execute `database/phase5-migration.sql` once after the earlier migrations. Back up `DaneshSchoolDb` first. A new database created from the current EF model includes the new tables automatically.

## API

- `GET /api/billing/summary` — Admin/Staff; invoice count, overdue count and currency-grouped totals.
- `GET /api/billing/invoices` — Admin/Staff/Parent/Student; optional `studentId` is honored for Admin/Staff, while Parent/Student scopes are enforced server-side.
- `POST /api/billing/invoices` — Admin/Staff; create an invoice and its lines.
- `POST /api/billing/invoices/{id}/payments` — Admin/Staff; record a confirmed payment.
- `PATCH /api/billing/invoices/{id}/cancel` — Admin/Staff; only invoices without confirmed payments can be cancelled.

Payment recording is a manual ledger operation in this phase. It does not charge a card, connect to a bank, or verify a transfer with a payment provider. A payment gateway integration requires provider credentials, webhook verification, idempotency and reconciliation before production use.

## Operational notes

- Use a dedicated accounting policy for tax, discounts, refunds, credit notes and invoice numbering before production rollout; these are not implemented in this phase.
- Do not aggregate totals across currencies. The dashboard groups financial values by currency.
- Keep payment references and financial records access restricted to authorized staff. Add a formal audit log and immutable accounting events before go-live.
