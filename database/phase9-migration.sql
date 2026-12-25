/* Danesh School Phase 9 - run once against DaneshSchoolDb after Phase 8 migration. */
IF OBJECT_ID(N'dbo.SchoolCalendarEvents', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.SchoolCalendarEvents
    (
        Id INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_SchoolCalendarEvents PRIMARY KEY,
        TitleFa NVARCHAR(200) NOT NULL,
        TitleEn NVARCHAR(200) NOT NULL,
        DescriptionFa NVARCHAR(MAX) NOT NULL CONSTRAINT DF_SchoolCalendarEvents_DescriptionFa DEFAULT N'',
        DescriptionEn NVARCHAR(MAX) NOT NULL CONSTRAINT DF_SchoolCalendarEvents_DescriptionEn DEFAULT N'',
        Category NVARCHAR(40) NOT NULL,
        StartsAtUtc DATETIME2 NOT NULL,
        EndsAtUtc DATETIME2 NOT NULL,
        Location NVARCHAR(200) NULL,
        TargetRole NVARCHAR(20) NOT NULL CONSTRAINT DF_SchoolCalendarEvents_TargetRole DEFAULT N'All',
        IsPublished BIT NOT NULL CONSTRAINT DF_SchoolCalendarEvents_IsPublished DEFAULT 1,
        CreatedByUserId INT NOT NULL,
        CreatedAtUtc DATETIME2 NOT NULL CONSTRAINT DF_SchoolCalendarEvents_CreatedAtUtc DEFAULT SYSUTCDATETIME(),
        UpdatedAtUtc DATETIME2 NULL,
        CONSTRAINT FK_SchoolCalendarEvents_Users_CreatedByUserId FOREIGN KEY (CreatedByUserId) REFERENCES dbo.Users(Id)
    );
    CREATE INDEX IX_SchoolCalendarEvents_StartsAtUtc_EndsAtUtc ON dbo.SchoolCalendarEvents(StartsAtUtc, EndsAtUtc);
    CREATE INDEX IX_SchoolCalendarEvents_TargetRole_IsPublished ON dbo.SchoolCalendarEvents(TargetRole, IsPublished);
END;
GO
