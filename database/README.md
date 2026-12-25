# Database

SQL Server 2022 is started with Docker Compose from the repository root.

The development API creates the database and tables on first launch using EF Core `EnsureCreated` and inserts a development admin and three sample course records. Do not use the development credentials in production.

For a production rollout, introduce EF Core migrations and a controlled migration deployment step. Do not combine `EnsureCreated` with migrations against the same database.

For existing databases, apply the phase-specific SQL scripts in order (Phase 3, Phase 4, Phase 5, then Phase 6) after a verified backup. New databases created from the current EF model include the phase tables automatically.

Phase 10 adds HR and payroll tables. For an existing Phase 9 database, back up first and execute `phase10-migration.sql` exactly once. Apply phase scripts sequentially when upgrading from an earlier database version. New databases created from the current EF model include these entities automatically.


## Phase 12
Run `phase12-migration.sql` once on the Phase 11 database to add metadata-only AI usage auditing. Configure the AI provider key only as a server environment variable; never commit it.


## Phase 14

Back up the Phase 13 database, then apply `phase14-migration.sql` once before starting the Phase 14 API. This adds TOTP MFA fields and the audit log table. For a brand-new database, the current EF Core `EnsureCreated` model already contains these objects; do not apply the incremental script afterward unless you confirm the columns and table are absent.

## Phase 15 — Multi-tenant upgrade

For an existing Phase 14 database, back up first and apply `phase15-migration.sql` exactly once. It creates the tenant/workspace tables, assigns existing auditable records to tenant 1 (`danesh-school`), adds tenant ownership columns and tenant-scoped unique indexes. Fresh databases created with the Phase 15 EF model already contain the new tables; do not apply the migration again. See `../docs/phase15-multi-tenant.md` for release sequencing and known boundaries.


## Phase 16
For an existing Phase 15 database, back up first and apply `phase16-migration.sql` once. The API seeds the permission catalog at startup. Fresh databases created from the Phase 16 model already contain the RBAC tables; do not apply the migration a second time.


## Phase 17 — SaaS Billing

For an existing Phase 16 database, take a backup and run `phase17-migration.sql` once. It creates subscription plans, tenant subscriptions, invoices and payment ledger tables, seeds four plans and initializes a 14-day trial for tenants without an active/pending/trial subscription. Do not run this script against a fresh database already created from the Phase 17 model.

## Phase 18 migration

For an existing Phase 17 SQL Server database, take a backup and run `phase18-migration.sql` once. It adds Stripe Checkout session metadata to subscription invoices, Stripe customer/subscription identifiers and the idempotent webhook event ledger. Fresh databases created from the Phase 18 EF model must not run this migration again. See `docs/phase18-payment-gateway.md` for Stripe setup and webhook event configuration.


## Phase 21

For an existing Phase 20 database, back up SQL Server and apply `phase21-migration.sql` once. New EF-created databases already include Phase 21 entities; do not reapply the migration. See `../docs/phase21-personalized-learning.md`.
