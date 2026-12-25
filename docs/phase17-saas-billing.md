# Phase 17 — SaaS Subscription & Commercial Billing

## Scope

Phase 17 introduces the commercial subscription foundation for the multi-tenant Danesh School platform.

- Global subscription catalogue: Free, Basic, Professional and Enterprise.
- Tenant-scoped subscription records and billing periods.
- Trial subscription initialization for the existing tenant and newly provisioned tenants.
- Subscription plan selection with monthly or annual billing.
- Tenant-scoped invoices and payment ledger entries.
- Platform-admin overview, invoice review and manual payment reconciliation.
- Subscription usage endpoint for student, user and active-branch counts.
- End-of-period cancellation request.

## API

| Method | Endpoint | Access | Purpose |
|---|---|---|---|
| GET | `/api/saas/plans` | Authenticated | Active plan catalogue |
| POST | `/api/saas/platform/plans` | PlatformAdmin | Create a plan |
| PUT | `/api/saas/platform/plans/{id}` | PlatformAdmin | Update a plan |
| GET | `/api/saas/subscription` | Admin, Staff | Current subscription and invoices |
| GET | `/api/saas/usage` | Admin, Staff | Current usage against plan limits |
| POST | `/api/saas/subscribe` | Admin | Create pending subscription and invoice |
| POST | `/api/saas/subscription/cancel` | Admin | Request cancellation at period end |
| GET | `/api/saas/platform/overview` | PlatformAdmin | Tenant and subscription overview |
| GET | `/api/saas/platform/invoices` | PlatformAdmin | Cross-tenant invoice queue |
| POST | `/api/saas/platform/invoices/{id}/confirm-payment` | PlatformAdmin | Manually reconcile a payment |

## Payment integration boundary

This release deliberately does **not** claim to process card payments or connect to a payment provider. A tenant requests a plan, receives a pending invoice, and the platform billing operator reconciles the payment outside the application before recording confirmation. Provider-specific checkout, signed webhooks, idempotency keys and refund workflows must be implemented when a payment provider and merchant account are selected.

## Entitlements and limits

The API exposes plan limits and current usage. This release does not yet enforce every limit at every write endpoint. Before commercial launch, add centralized entitlement checks to all student, user and branch creation paths and add feature-gate checks to protected modules. Do not treat the usage endpoint as a security boundary.

## Migration

1. Back up SQL Server.
2. For an existing Phase 16 database, run `database/phase17-migration.sql` once.
3. For a fresh database created from the Phase 17 model, do not run the SQL migration again.
4. Configure platform-admin credentials and use a PlatformAdmin account to reconcile invoices.

## Operational notes

- Amounts are stored as decimal(18,2); currency is captured on the plan and invoice.
- Invoice numbers are tenant-scoped and unique.
- Subscription, invoice and payment rows carry TenantId and use the existing tenant query filter.
- Platform-admin cross-tenant reads explicitly bypass tenant filters; payment reconciliation switches the scoped tenant context to the invoice's tenant before saving the payment ledger row.
- Tax is currently zero and must be configured according to the seller's jurisdiction before invoicing customers.
- Do not enable automated suspension until grace periods, legal notice requirements, data export and recovery behavior are defined.
