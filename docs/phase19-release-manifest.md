# Danesh School — Phase 19 Release Manifest

## Included
- Platform finance analytics API and bilingual platform finance screen.
- Currency-specific MRR/ARR, paid invoice and refund reporting, preliminary churn metric.
- Subscription invoice register and Stimulsoft React Viewer report initialization endpoint.
- Recurring subscription invoice creation from Stripe invoice-success webhooks with provider invoice idempotency.
- Refund request, approval/rejection/completion workflow with processor reference requirement.
- Payment dispute register with evidence deadline metadata.
- Subscription capacity enforcement for student, user and branch creation endpoints.
- Seven-day payment-failure grace period for core write operations, cleared after successful payment.
- SQL Server migration and HTTP smoke tests.

## Upgrade
1. Back up the Phase 18 SQL Server database.
2. Apply `database/phase19-migration.sql` exactly once.
3. Deploy the API and frontend together.
4. Verify PlatformAdmin access to `/admin/platform-finance`.
5. Run `docs/phase19-smoke-tests.http` with a PlatformAdmin token.

## Known limitations
- Refunds are tracked/reconciled, not executed through Stripe by this release.
- Dispute tracking is manual; provider webhook synchronization and evidence submission are follow-up work.
- Quota middleware currently covers students, users and branches only; other resource creation endpoints require the same policy integration.
- MRR/ARR are grouped by currency. Churn is a preliminary operational indicator, not cohort or revenue churn.
- Tax compliance, invoice legal numbering, VAT validation and e-invoicing depend on seller jurisdiction and are not certified by this release.
- Actual .NET build, SQL migration execution and Stripe integration tests must be run in the deployment environment.
