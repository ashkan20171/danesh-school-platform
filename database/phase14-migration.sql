/* Danesh School Phase 14 - run once against DaneshSchoolDb after a full backup. */
IF COL_LENGTH('dbo.Users', 'MfaEnabled') IS NULL
    ALTER TABLE dbo.Users ADD MfaEnabled bit NOT NULL CONSTRAINT DF_Users_MfaEnabled DEFAULT (0);
GO
IF COL_LENGTH('dbo.Users', 'MfaSecretProtected') IS NULL
    ALTER TABLE dbo.Users ADD MfaSecretProtected nvarchar(1000) NULL;
GO
IF OBJECT_ID('dbo.AuditLogs', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.AuditLogs (
        Id int IDENTITY(1,1) NOT NULL CONSTRAINT PK_AuditLogs PRIMARY KEY,
        CreatedAtUtc datetime2 NOT NULL,
        UpdatedAtUtc datetime2 NULL,
        ActorUserId int NULL,
        Action nvarchar(30) NOT NULL,
        EntityName nvarchar(160) NOT NULL,
        EntityKey nvarchar(100) NOT NULL,
        ChangedFields nvarchar(2000) NOT NULL,
        RequestPath nvarchar(500) NULL,
        HttpMethod nvarchar(12) NULL,
        IpAddress nvarchar(64) NULL,
        TraceId nvarchar(64) NULL,
        CONSTRAINT FK_AuditLogs_Users_ActorUserId FOREIGN KEY (ActorUserId) REFERENCES dbo.Users(Id) ON DELETE SET NULL
    );
    CREATE INDEX IX_AuditLogs_CreatedAtUtc_ActorUserId ON dbo.AuditLogs(CreatedAtUtc DESC, ActorUserId);
END;
GO

IF COL_LENGTH('dbo.Users', 'MfaLastUsedStep') IS NULL
    ALTER TABLE dbo.Users ADD MfaLastUsedStep bigint NULL;
GO
