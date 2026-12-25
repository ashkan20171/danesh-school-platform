/* Danesh School Phase 19 - Enterprise billing operations
   Apply once to an existing Phase 18 SQL Server database after taking a backup. */
IF COL_LENGTH(N'dbo.TenantSubscriptions', N'GracePeriodEndsAtUtc') IS NULL
    ALTER TABLE dbo.TenantSubscriptions ADD GracePeriodEndsAtUtc datetime2 NULL;
GO
IF COL_LENGTH(N'dbo.SubscriptionInvoices', N'ProviderInvoiceId') IS NULL
    ALTER TABLE dbo.SubscriptionInvoices ADD ProviderInvoiceId nvarchar(160) NULL;
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_SubscriptionInvoices_ProviderInvoiceId' AND object_id = OBJECT_ID(N'dbo.SubscriptionInvoices'))
    CREATE UNIQUE INDEX IX_SubscriptionInvoices_ProviderInvoiceId ON dbo.SubscriptionInvoices(ProviderInvoiceId) WHERE ProviderInvoiceId IS NOT NULL;
GO
IF OBJECT_ID(N'dbo.SubscriptionRefundRequests', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.SubscriptionRefundRequests (
        Id int IDENTITY(1,1) NOT NULL CONSTRAINT PK_SubscriptionRefundRequests PRIMARY KEY,
        TenantId int NOT NULL,
        InvoiceId int NOT NULL,
        Amount decimal(18,2) NOT NULL,
        Currency nvarchar(3) NOT NULL,
        Reason nvarchar(500) NOT NULL,
        Status nvarchar(30) NOT NULL CONSTRAINT DF_SubscriptionRefundRequests_Status DEFAULT N'Requested',
        ProviderRefundId nvarchar(160) NULL,
        ResolutionNote nvarchar(500) NULL,
        ResolvedAtUtc datetime2 NULL,
        CreatedAtUtc datetime2 NOT NULL CONSTRAINT DF_SubscriptionRefundRequests_Created DEFAULT SYSUTCDATETIME(),
        UpdatedAtUtc datetime2 NULL,
        CONSTRAINT FK_SubscriptionRefundRequests_Invoices FOREIGN KEY (InvoiceId) REFERENCES dbo.SubscriptionInvoices(Id)
    );
    CREATE INDEX IX_SubscriptionRefundRequests_TenantId_Status ON dbo.SubscriptionRefundRequests(TenantId, Status);
END;
GO
IF OBJECT_ID(N'dbo.SubscriptionDisputes', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.SubscriptionDisputes (
        Id int IDENTITY(1,1) NOT NULL CONSTRAINT PK_SubscriptionDisputes PRIMARY KEY,
        TenantId int NOT NULL,
        InvoiceId int NOT NULL,
        Provider nvarchar(30) NOT NULL,
        ProviderDisputeId nvarchar(160) NOT NULL,
        Amount decimal(18,2) NOT NULL,
        Currency nvarchar(3) NOT NULL,
        Status nvarchar(40) NOT NULL CONSTRAINT DF_SubscriptionDisputes_Status DEFAULT N'NeedsResponse',
        EvidenceDueAtUtc datetime2 NULL,
        ResolutionNote nvarchar(500) NULL,
        CreatedAtUtc datetime2 NOT NULL CONSTRAINT DF_SubscriptionDisputes_Created DEFAULT SYSUTCDATETIME(),
        UpdatedAtUtc datetime2 NULL,
        CONSTRAINT FK_SubscriptionDisputes_Invoices FOREIGN KEY (InvoiceId) REFERENCES dbo.SubscriptionInvoices(Id)
    );
    CREATE UNIQUE INDEX UX_SubscriptionDisputes_Provider_DisputeId ON dbo.SubscriptionDisputes(Provider, ProviderDisputeId);
    CREATE INDEX IX_SubscriptionDisputes_TenantId_Status ON dbo.SubscriptionDisputes(TenantId, Status);
END;
GO
