/* Danesh School Phase 13 - mobile device registration
   Run once against the existing DaneshSchoolDb database after taking a backup. */
IF OBJECT_ID(N'dbo.MobileDevices', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.MobileDevices
    (
        Id int IDENTITY(1,1) NOT NULL CONSTRAINT PK_MobileDevices PRIMARY KEY,
        UserId int NOT NULL,
        ExpoPushToken nvarchar(200) NOT NULL,
        Platform nvarchar(20) NOT NULL,
        DeviceName nvarchar(120) NULL,
        LastSeenAtUtc datetime2 NOT NULL CONSTRAINT DF_MobileDevices_LastSeenAtUtc DEFAULT SYSUTCDATETIME(),
        RevokedAtUtc datetime2 NULL,
        CreatedAtUtc datetime2 NOT NULL CONSTRAINT DF_MobileDevices_CreatedAtUtc DEFAULT SYSUTCDATETIME(),
        UpdatedAtUtc datetime2 NULL,
        CONSTRAINT FK_MobileDevices_Users_UserId FOREIGN KEY (UserId) REFERENCES dbo.Users(Id) ON DELETE CASCADE
    );
    CREATE UNIQUE INDEX IX_MobileDevices_ExpoPushToken ON dbo.MobileDevices(ExpoPushToken);
    CREATE INDEX IX_MobileDevices_UserId_RevokedAtUtc ON dbo.MobileDevices(UserId, RevokedAtUtc);
END;
GO
