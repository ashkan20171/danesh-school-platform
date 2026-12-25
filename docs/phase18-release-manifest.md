# Phase 18 Release Manifest

- Stripe-hosted recurring Checkout integration.
- Signed Stripe webhook endpoint and idempotent event ledger.
- Subscription payment activation and failed/deleted subscription status handling.
- Tenant subscription provider identifiers.
- Subscription UI checkout redirect and retry endpoint.
- SQL Server migration: `database/phase18-migration.sql`.
- Operations guide: `docs/phase18-payment-gateway.md`.
- Smoke-test request collection: `docs/phase18-smoke-tests.http`.

Before release: configure Stripe secrets and HTTPS return URLs, configure Stripe Automatic Tax and tax registrations, run migration on a backup-restored staging database, complete Stripe CLI webhook tests, then run .NET/React builds and end-to-end subscription tests.
