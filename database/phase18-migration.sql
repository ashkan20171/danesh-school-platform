/* Danesh School Phase 18 — Stripe checkout and verified webhook ledger.
   Back up first. Run once against an existing Phase 17 database.
   Fresh databases created from the Phase 18 EF model must not run this script. */
SET XACT_ABORT ON;
BEGIN TRANSACTION;

IF COL_LENGTH('dbo.TenantSubscriptions', 'ProviderCustomerId') IS NULL
    ALTER TABLE dbo.TenantSubscriptions ADD ProviderCustomerId nvarchar(120) NULL;
IF COL_LENGTH('dbo.TenantSubscriptions', 'ProviderSubscriptionId') IS NULL
    ALTER TABLE dbo.TenantSubscriptions ADD ProviderSubscriptionId nvarchar(120) NULL;
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name=N'IX_TenantSubscriptions_ProviderSubscriptionId' AND object_id=OBJECT_ID(N'dbo.TenantSubscriptions'))
    CREATE UNIQUE INDEX IX_TenantSubscriptions_ProviderSubscriptionId ON dbo.TenantSubscriptions(ProviderSubscriptionId) WHERE ProviderSubscriptionId IS NOT NULL;

IF COL_LENGTH('dbo.SubscriptionInvoices', 'StripeCheckoutSessionId') IS NULL
    ALTER TABLE dbo.SubscriptionInvoices ADD StripeCheckoutSessionId nvarchar(120) NULL;
IF COL_LENGTH('dbo.SubscriptionInvoices', 'StripeCheckoutUrl') IS NULL
    ALTER TABLE dbo.SubscriptionInvoices ADD StripeCheckoutUrl nvarchar(2048) NULL;
IF COL_LENGTH('dbo.SubscriptionInvoices', 'StripeCheckoutExpiresAtUtc') IS NULL
    ALTER TABLE dbo.SubscriptionInvoices ADD StripeCheckoutExpiresAtUtc datetime2 NULL;
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name=N'IX_SubscriptionInvoices_StripeCheckoutSessionId' AND object_id=OBJECT_ID(N'dbo.SubscriptionInvoices'))
    CREATE UNIQUE INDEX IX_SubscriptionInvoices_StripeCheckoutSessionId ON dbo.SubscriptionInvoices(StripeCheckoutSessionId) WHERE StripeCheckoutSessionId IS NOT NULL;

IF OBJECT_ID(N'dbo.PaymentWebhookEvents', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.PaymentWebhookEvents (
        Id int IDENTITY(1,1) NOT NULL CONSTRAINT PK_PaymentWebhookEvents PRIMARY KEY,
        Provider nvarchar(30) NOT NULL,
        EventId nvarchar(160) NOT NULL,
        EventType nvarchar(120) NOT NULL,
        ReceivedAtUtc datetime2 NOT NULL,
        ProcessedAtUtc datetime2 NULL,
        Status nvarchar(30) NOT NULL
    );
    CREATE UNIQUE INDEX IX_PaymentWebhookEvents_Provider_EventId ON dbo.PaymentWebhookEvents(Provider, EventId);
END;
COMMIT TRANSACTION;
