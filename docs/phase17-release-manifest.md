# Phase 17 Release Manifest

- Product: Danesh School
- Phase: 17 — SaaS Subscription & Commercial Billing
- Backend: ASP.NET Core Web API / .NET 10
- Database: SQL Server
- Reporting: Stimulsoft Reports retained
- Platforms: Web and React Native / Expo
- Languages: Persian and English

## Added

- Subscription plan catalogue and platform plan administration endpoints.
- Tenant subscription lifecycle foundation (trial, pending, active, cancellation-at-period-end).
- Tenant-scoped subscription invoices and payment ledger.
- Monthly and annual plan selection.
- Platform billing overview, invoice queue and manual payment reconciliation.
- Tenant usage/plan-limit visibility.
- Trial initialization for existing tenant and tenant provisioning flow.
- SQL migration, API smoke-test collection and operational documentation.

## Not included / launch blockers

- No payment gateway checkout or webhook integration.
- No automated tax/VAT calculation or legally compliant invoice PDF generation.
- Plan limits are reported but not yet centrally enforced on every write endpoint.
- No automated dunning, grace-period suspension, refunds, proration or subscription renewal job.
- No production build or live SQL migration test was possible in the current environment.

## Migration

Existing Phase 16 database: back up, then run `database/phase17-migration.sql` once.
Fresh Phase 17 database: use the EF model / EnsureCreated path and do not run the migration again.
