/* Danesh School Phase 17 - SaaS subscriptions and commercial billing
   Run once against an existing Phase 16 SQL Server database after taking a backup.
   Fresh databases created from the Phase 17 EF model must not run this script again. */
SET XACT_ABORT ON;
BEGIN TRANSACTION;

IF OBJECT_ID(N'dbo.SubscriptionPlans', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.SubscriptionPlans (
        Id int IDENTITY(1,1) NOT NULL CONSTRAINT PK_SubscriptionPlans PRIMARY KEY,
        Code nvarchar(40) NOT NULL,
        NameFa nvarchar(120) NOT NULL,
        NameEn nvarchar(120) NOT NULL,
        MonthlyPrice decimal(18,2) NOT NULL,
        AnnualPrice decimal(18,2) NOT NULL,
        Currency nvarchar(3) NOT NULL,
        MaxStudents int NOT NULL,
        MaxUsers int NOT NULL,
        MaxBranches int NOT NULL,
        FeaturesJson nvarchar(4000) NOT NULL,
        IsActive bit NOT NULL CONSTRAINT DF_SubscriptionPlans_IsActive DEFAULT(1),
        SortOrder int NOT NULL,
        CreatedAtUtc datetime2 NOT NULL CONSTRAINT DF_SubscriptionPlans_CreatedAtUtc DEFAULT(SYSUTCDATETIME())
    );
    CREATE UNIQUE INDEX IX_SubscriptionPlans_Code ON dbo.SubscriptionPlans(Code);
END;

IF OBJECT_ID(N'dbo.TenantSubscriptions', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.TenantSubscriptions (
        Id int IDENTITY(1,1) NOT NULL CONSTRAINT PK_TenantSubscriptions PRIMARY KEY,
        TenantId int NOT NULL,
        PlanId int NOT NULL,
        Status nvarchar(30) NOT NULL,
        BillingCycle nvarchar(20) NOT NULL,
        StartsAtUtc datetime2 NOT NULL,
        CurrentPeriodStartsAtUtc datetime2 NOT NULL,
        CurrentPeriodEndsAtUtc datetime2 NOT NULL,
        TrialEndsAtUtc datetime2 NULL,
        CancelledAtUtc datetime2 NULL,
        CancelAtPeriodEnd bit NOT NULL,
        CreatedAtUtc datetime2 NOT NULL,
        UpdatedAtUtc datetime2 NULL,
        CONSTRAINT FK_TenantSubscriptions_Tenants FOREIGN KEY(TenantId) REFERENCES dbo.Tenants(Id),
        CONSTRAINT FK_TenantSubscriptions_SubscriptionPlans FOREIGN KEY(PlanId) REFERENCES dbo.SubscriptionPlans(Id)
    );
    CREATE INDEX IX_TenantSubscriptions_TenantId_Status_CurrentPeriodEndsAtUtc ON dbo.TenantSubscriptions(TenantId, Status, CurrentPeriodEndsAtUtc);
    CREATE UNIQUE INDEX IX_TenantSubscriptions_TenantId_Pending ON dbo.TenantSubscriptions(TenantId) WHERE Status=N'Pending';
    CREATE UNIQUE INDEX IX_TenantSubscriptions_TenantId_Active ON dbo.TenantSubscriptions(TenantId) WHERE Status=N'Active';
END;

IF OBJECT_ID(N'dbo.SubscriptionInvoices', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.SubscriptionInvoices (
        Id int IDENTITY(1,1) NOT NULL CONSTRAINT PK_SubscriptionInvoices PRIMARY KEY,
        TenantId int NOT NULL,
        InvoiceNumber nvarchar(40) NOT NULL,
        SubscriptionId int NOT NULL,
        Subtotal decimal(18,2) NOT NULL,
        TaxAmount decimal(18,2) NOT NULL,
        Total decimal(18,2) NOT NULL,
        Currency nvarchar(3) NOT NULL,
        Status nvarchar(30) NOT NULL,
        IssuedAtUtc datetime2 NOT NULL,
        DueAtUtc datetime2 NOT NULL,
        PaidAtUtc datetime2 NULL,
        CreatedAtUtc datetime2 NOT NULL,
        UpdatedAtUtc datetime2 NULL,
        CONSTRAINT FK_SubscriptionInvoices_Tenants FOREIGN KEY(TenantId) REFERENCES dbo.Tenants(Id),
        CONSTRAINT FK_SubscriptionInvoices_TenantSubscriptions FOREIGN KEY(SubscriptionId) REFERENCES dbo.TenantSubscriptions(Id)
    );
    CREATE UNIQUE INDEX IX_SubscriptionInvoices_TenantId_InvoiceNumber ON dbo.SubscriptionInvoices(TenantId, InvoiceNumber);
END;

IF OBJECT_ID(N'dbo.SubscriptionPayments', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.SubscriptionPayments (
        Id int IDENTITY(1,1) NOT NULL CONSTRAINT PK_SubscriptionPayments PRIMARY KEY,
        TenantId int NOT NULL,
        InvoiceId int NOT NULL,
        Amount decimal(18,2) NOT NULL,
        Currency nvarchar(3) NOT NULL,
        Provider nvarchar(40) NOT NULL,
        Status nvarchar(30) NOT NULL,
        ProviderReference nvarchar(160) NULL,
        Notes nvarchar(max) NULL,
        CreatedAtUtc datetime2 NOT NULL,
        ConfirmedAtUtc datetime2 NULL,
        UpdatedAtUtc datetime2 NULL,
        CONSTRAINT FK_SubscriptionPayments_Tenants FOREIGN KEY(TenantId) REFERENCES dbo.Tenants(Id),
        CONSTRAINT FK_SubscriptionPayments_SubscriptionInvoices FOREIGN KEY(InvoiceId) REFERENCES dbo.SubscriptionInvoices(Id)
    );
    CREATE INDEX IX_SubscriptionPayments_TenantId_InvoiceId_ProviderReference ON dbo.SubscriptionPayments(TenantId, InvoiceId, ProviderReference);
    CREATE UNIQUE INDEX IX_SubscriptionPayments_TenantId_InvoiceId_Confirmed ON dbo.SubscriptionPayments(TenantId, InvoiceId) WHERE Status=N'Confirmed';
END;

IF NOT EXISTS (SELECT 1 FROM dbo.SubscriptionPlans WHERE Code = N'free')
    INSERT dbo.SubscriptionPlans(Code,NameFa,NameEn,MonthlyPrice,AnnualPrice,Currency,MaxStudents,MaxUsers,MaxBranches,FeaturesJson,IsActive,SortOrder)
    VALUES(N'free',N'رایگان',N'Free',0,0,N'EUR',100,5,1,N'["core","attendance","grades"]',1,1);
IF NOT EXISTS (SELECT 1 FROM dbo.SubscriptionPlans WHERE Code = N'basic')
    INSERT dbo.SubscriptionPlans(Code,NameFa,NameEn,MonthlyPrice,AnnualPrice,Currency,MaxStudents,MaxUsers,MaxBranches,FeaturesJson,IsActive,SortOrder)
    VALUES(N'basic',N'پایه',N'Basic',19,190,N'EUR',500,20,2,N'["core","attendance","grades","reports"]',1,2);
IF NOT EXISTS (SELECT 1 FROM dbo.SubscriptionPlans WHERE Code = N'professional')
    INSERT dbo.SubscriptionPlans(Code,NameFa,NameEn,MonthlyPrice,AnnualPrice,Currency,MaxStudents,MaxUsers,MaxBranches,FeaturesJson,IsActive,SortOrder)
    VALUES(N'professional',N'حرفه‌ای',N'Professional',49,490,N'EUR',2000,100,10,N'["core","attendance","grades","reports","hr","transport","ai"]',1,3);
IF NOT EXISTS (SELECT 1 FROM dbo.SubscriptionPlans WHERE Code = N'enterprise')
    INSERT dbo.SubscriptionPlans(Code,NameFa,NameEn,MonthlyPrice,AnnualPrice,Currency,MaxStudents,MaxUsers,MaxBranches,FeaturesJson,IsActive,SortOrder)
    VALUES(N'enterprise',N'سازمانی',N'Enterprise',149,1490,N'EUR',100000,10000,1000,N'["all"]',1,4);

DECLARE @FreePlanId int = (SELECT Id FROM dbo.SubscriptionPlans WHERE Code=N'free');
INSERT dbo.TenantSubscriptions(TenantId,PlanId,Status,BillingCycle,StartsAtUtc,CurrentPeriodStartsAtUtc,CurrentPeriodEndsAtUtc,TrialEndsAtUtc,CancelAtPeriodEnd,CreatedAtUtc)
SELECT t.Id,@FreePlanId,N'Trial',N'Monthly',SYSUTCDATETIME(),SYSUTCDATETIME(),DATEADD(day,14,SYSUTCDATETIME()),DATEADD(day,14,SYSUTCDATETIME()),0,SYSUTCDATETIME()
FROM dbo.Tenants t
WHERE NOT EXISTS (SELECT 1 FROM dbo.TenantSubscriptions s WHERE s.TenantId=t.Id AND s.Status IN (N'Trial',N'Active',N'Pending'));

COMMIT TRANSACTION;
