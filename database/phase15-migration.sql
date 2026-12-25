/* Danesh School Phase 15 - Multi-tenant foundation
   Back up the database before applying. Run once against an existing Phase 14 database.
   Fresh databases created from the Phase 15 EF model already contain these objects. */
SET XACT_ABORT ON;
BEGIN TRANSACTION;

IF OBJECT_ID(N'dbo.Tenants', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Tenants (
        Id int IDENTITY(1,1) NOT NULL CONSTRAINT PK_Tenants PRIMARY KEY,
        Name nvarchar(200) NOT NULL,
        Slug nvarchar(80) NOT NULL,
        Status nvarchar(30) NOT NULL CONSTRAINT DF_Tenants_Status DEFAULT N'Active',
        DefaultLanguage nvarchar(2) NOT NULL CONSTRAINT DF_Tenants_DefaultLanguage DEFAULT N'fa',
        TimeZone nvarchar(100) NOT NULL CONSTRAINT DF_Tenants_TimeZone DEFAULT N'Europe/Berlin',
        Currency nvarchar(3) NOT NULL CONSTRAINT DF_Tenants_Currency DEFAULT N'EUR',
        CreatedAtUtc datetime2 NOT NULL CONSTRAINT DF_Tenants_CreatedAtUtc DEFAULT SYSUTCDATETIME()
    );
    CREATE UNIQUE INDEX IX_Tenants_Slug ON dbo.Tenants(Slug);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.Tenants WHERE Id = 1)
BEGIN
    SET IDENTITY_INSERT dbo.Tenants ON;
    INSERT dbo.Tenants (Id, Name, Slug, Status, DefaultLanguage, TimeZone, Currency)
    VALUES (1, N'مدرسه دانش', N'danesh-school', N'Active', N'fa', N'Europe/Berlin', N'EUR');
    SET IDENTITY_INSERT dbo.Tenants OFF;
END;

/* Every existing auditable aggregate is assigned to the original tenant. */
DECLARE @table sysname, @sql nvarchar(max);
DECLARE tenant_tables CURSOR LOCAL FAST_FORWARD FOR
    SELECT t.name
    FROM sys.tables t
    INNER JOIN sys.columns c ON c.object_id = t.object_id AND c.name = N'CreatedAtUtc'
    WHERE t.schema_id = SCHEMA_ID(N'dbo') AND t.name <> N'Tenants'
      AND NOT EXISTS (SELECT 1 FROM sys.columns x WHERE x.object_id = t.object_id AND x.name = N'TenantId');
OPEN tenant_tables;
FETCH NEXT FROM tenant_tables INTO @table;
WHILE @@FETCH_STATUS = 0
BEGIN
    SET @sql = N'ALTER TABLE dbo.' + QUOTENAME(@table) + N' ADD TenantId int NOT NULL CONSTRAINT ' + QUOTENAME(N'DF_' + @table + N'_TenantId') + N' DEFAULT (1) WITH VALUES;';
    EXEC sys.sp_executesql @sql;
    FETCH NEXT FROM tenant_tables INTO @table;
END;
CLOSE tenant_tables;
DEALLOCATE tenant_tables;

IF OBJECT_ID(N'dbo.Branches', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Branches (
        Id int IDENTITY(1,1) NOT NULL CONSTRAINT PK_Branches PRIMARY KEY,
        TenantId int NOT NULL CONSTRAINT DF_Branches_TenantId DEFAULT (1),
        Name nvarchar(200) NOT NULL, Code nvarchar(40) NOT NULL, Address nvarchar(max) NULL, Phone nvarchar(max) NULL,
        IsMain bit NOT NULL, IsActive bit NOT NULL, CreatedAtUtc datetime2 NOT NULL, UpdatedAtUtc datetime2 NULL,
        CONSTRAINT FK_Branches_Tenants FOREIGN KEY (TenantId) REFERENCES dbo.Tenants(Id)
    );
    CREATE UNIQUE INDEX IX_Branches_TenantId_Code ON dbo.Branches(TenantId, Code);
END;
IF OBJECT_ID(N'dbo.AcademicYears', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.AcademicYears (
        Id int IDENTITY(1,1) NOT NULL CONSTRAINT PK_AcademicYears PRIMARY KEY,
        TenantId int NOT NULL CONSTRAINT DF_AcademicYears_TenantId DEFAULT (1),
        Name nvarchar(50) NOT NULL, StartsOn date NOT NULL, EndsOn date NOT NULL, IsCurrent bit NOT NULL, IsClosed bit NOT NULL,
        CreatedAtUtc datetime2 NOT NULL, UpdatedAtUtc datetime2 NULL,
        CONSTRAINT FK_AcademicYears_Tenants FOREIGN KEY (TenantId) REFERENCES dbo.Tenants(Id)
    );
    CREATE UNIQUE INDEX IX_AcademicYears_TenantId_Name ON dbo.AcademicYears(TenantId, Name);
END;
IF OBJECT_ID(N'dbo.AcademicTerms', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.AcademicTerms (
        Id int IDENTITY(1,1) NOT NULL CONSTRAINT PK_AcademicTerms PRIMARY KEY,
        TenantId int NOT NULL CONSTRAINT DF_AcademicTerms_TenantId DEFAULT (1),
        AcademicYearId int NOT NULL, Name nvarchar(50) NOT NULL, StartsOn date NOT NULL, EndsOn date NOT NULL,
        CreatedAtUtc datetime2 NOT NULL, UpdatedAtUtc datetime2 NULL,
        CONSTRAINT FK_AcademicTerms_Tenants FOREIGN KEY (TenantId) REFERENCES dbo.Tenants(Id),
        CONSTRAINT FK_AcademicTerms_AcademicYears FOREIGN KEY (AcademicYearId) REFERENCES dbo.AcademicYears(Id)
    );
    CREATE UNIQUE INDEX IX_AcademicTerms_TenantId_AcademicYearId_Name ON dbo.AcademicTerms(TenantId, AcademicYearId, Name);
END;
IF OBJECT_ID(N'dbo.OrganizationUnits', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.OrganizationUnits (
        Id int IDENTITY(1,1) NOT NULL CONSTRAINT PK_OrganizationUnits PRIMARY KEY,
        TenantId int NOT NULL CONSTRAINT DF_OrganizationUnits_TenantId DEFAULT (1),
        Name nvarchar(160) NOT NULL, Code nvarchar(40) NOT NULL, UnitType nvarchar(40) NOT NULL, ParentUnitId int NULL,
        IsActive bit NOT NULL, CreatedAtUtc datetime2 NOT NULL, UpdatedAtUtc datetime2 NULL,
        CONSTRAINT FK_OrganizationUnits_Tenants FOREIGN KEY (TenantId) REFERENCES dbo.Tenants(Id)
    );
    CREATE UNIQUE INDEX IX_OrganizationUnits_TenantId_Code ON dbo.OrganizationUnits(TenantId, Code);
END;

/* Enforce a tenant reference for every pre-existing tenant-owned table. */
DECLARE @fkTable sysname, @fkSql nvarchar(max);
DECLARE tenant_fk_tables CURSOR LOCAL FAST_FORWARD FOR
    SELECT t.name FROM sys.tables t
    INNER JOIN sys.columns c ON c.object_id = t.object_id AND c.name = N'TenantId'
    WHERE t.schema_id = SCHEMA_ID(N'dbo') AND t.name <> N'Tenants';
OPEN tenant_fk_tables;
FETCH NEXT FROM tenant_fk_tables INTO @fkTable;
WHILE @@FETCH_STATUS = 0
BEGIN
    IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE parent_object_id = OBJECT_ID(N'dbo.' + @fkTable) AND name = N'FK_' + @fkTable + N'_Tenants')
    BEGIN
        SET @fkSql = N'ALTER TABLE dbo.' + QUOTENAME(@fkTable) + N' WITH CHECK ADD CONSTRAINT ' + QUOTENAME(N'FK_' + @fkTable + N'_Tenants') + N' FOREIGN KEY (TenantId) REFERENCES dbo.Tenants(Id);';
        EXEC sys.sp_executesql @fkSql;
    END;
    FETCH NEXT FROM tenant_fk_tables INTO @fkTable;
END;
CLOSE tenant_fk_tables;
DEALLOCATE tenant_fk_tables;

/* Replace global business-key uniqueness with tenant-scoped uniqueness. */
DECLARE @drop nvarchar(max) = N'';
SELECT @drop = @drop + N'DROP INDEX ' + QUOTENAME(i.name) + N' ON dbo.' + QUOTENAME(t.name) + N';' + CHAR(10)
FROM sys.indexes i
JOIN sys.tables t ON t.object_id = i.object_id
WHERE t.schema_id = SCHEMA_ID(N'dbo') AND i.is_unique = 1 AND i.is_primary_key = 0
  AND i.name IN (N'IX_Users_Email', N'IX_Students_StudentNumber', N'IX_EmployeeProfiles_EmployeeNumber', N'IX_EmployeeProfiles_UserId', N'IX_EmploymentContracts_ContractNumber', N'IX_PayrollPeriods_Year_Month', N'IX_PayrollSlips_PeriodId_EmployeeId', N'IX_StudentGuardians_StudentId_UserId', N'IX_NewsArticles_Slug', N'IX_Enrollments_StudentId_ClassId', N'IX_AttendanceRecords_StudentId_ClassId_AttendanceDate', N'IX_ExamAnswers_AttemptId_QuestionId', N'IX_FeeInvoices_InvoiceNumber', N'IX_FeePayments_InvoiceId_Reference', N'IX_LibraryBooks_Isbn', N'IX_InventoryItems_Sku', N'IX_TransportVehicles_PlateNumber', N'IX_MobileDevices_ExpoPushToken', N'IX_TransportTrips_RouteId_TripDate_Direction');
IF LEN(@drop) > 0 EXEC sys.sp_executesql @drop;

/* The tenant-aware news slug index requires a bounded SQL Server key column. */
IF OBJECT_ID(N'dbo.NewsArticles', N'U') IS NOT NULL AND COL_LENGTH(N'dbo.NewsArticles', N'Slug') IS NOT NULL
BEGIN
    IF EXISTS (SELECT 1 FROM dbo.NewsArticles WHERE LEN(Slug) > 180)
        THROW 51015, 'NewsArticles.Slug contains values longer than 180 characters; clean them before applying Phase 15.', 1;
    ALTER TABLE dbo.NewsArticles ALTER COLUMN Slug nvarchar(180) NOT NULL;
END;

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'dbo.Users') AND name = N'IX_Users_TenantId_Email') CREATE UNIQUE INDEX IX_Users_TenantId_Email ON dbo.Users(TenantId, Email);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'dbo.Students') AND name = N'IX_Students_TenantId_StudentNumber') CREATE UNIQUE INDEX IX_Students_TenantId_StudentNumber ON dbo.Students(TenantId, StudentNumber);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'dbo.EmployeeProfiles') AND name = N'IX_EmployeeProfiles_TenantId_EmployeeNumber') CREATE UNIQUE INDEX IX_EmployeeProfiles_TenantId_EmployeeNumber ON dbo.EmployeeProfiles(TenantId, EmployeeNumber);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'dbo.EmployeeProfiles') AND name = N'IX_EmployeeProfiles_TenantId_UserId') CREATE UNIQUE INDEX IX_EmployeeProfiles_TenantId_UserId ON dbo.EmployeeProfiles(TenantId, UserId);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'dbo.EmploymentContracts') AND name = N'IX_EmploymentContracts_TenantId_ContractNumber') CREATE UNIQUE INDEX IX_EmploymentContracts_TenantId_ContractNumber ON dbo.EmploymentContracts(TenantId, ContractNumber);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'dbo.PayrollPeriods') AND name = N'IX_PayrollPeriods_TenantId_Year_Month') CREATE UNIQUE INDEX IX_PayrollPeriods_TenantId_Year_Month ON dbo.PayrollPeriods(TenantId, Year, Month);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'dbo.PayrollSlips') AND name = N'IX_PayrollSlips_TenantId_PeriodId_EmployeeId') CREATE UNIQUE INDEX IX_PayrollSlips_TenantId_PeriodId_EmployeeId ON dbo.PayrollSlips(TenantId, PeriodId, EmployeeId);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'dbo.StudentGuardians') AND name = N'IX_StudentGuardians_TenantId_StudentId_UserId') CREATE UNIQUE INDEX IX_StudentGuardians_TenantId_StudentId_UserId ON dbo.StudentGuardians(TenantId, StudentId, UserId);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'dbo.NewsArticles') AND name = N'IX_NewsArticles_TenantId_Slug') CREATE UNIQUE INDEX IX_NewsArticles_TenantId_Slug ON dbo.NewsArticles(TenantId, Slug);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'dbo.Enrollments') AND name = N'IX_Enrollments_TenantId_StudentId_ClassId') CREATE UNIQUE INDEX IX_Enrollments_TenantId_StudentId_ClassId ON dbo.Enrollments(TenantId, StudentId, ClassId);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'dbo.AttendanceRecords') AND name = N'IX_AttendanceRecords_TenantId_StudentId_ClassId_AttendanceDate') CREATE UNIQUE INDEX IX_AttendanceRecords_TenantId_StudentId_ClassId_AttendanceDate ON dbo.AttendanceRecords(TenantId, StudentId, ClassId, AttendanceDate);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'dbo.ExamAnswers') AND name = N'IX_ExamAnswers_TenantId_AttemptId_QuestionId') CREATE UNIQUE INDEX IX_ExamAnswers_TenantId_AttemptId_QuestionId ON dbo.ExamAnswers(TenantId, AttemptId, QuestionId);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'dbo.FeeInvoices') AND name = N'IX_FeeInvoices_TenantId_InvoiceNumber') CREATE UNIQUE INDEX IX_FeeInvoices_TenantId_InvoiceNumber ON dbo.FeeInvoices(TenantId, InvoiceNumber);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'dbo.FeePayments') AND name = N'IX_FeePayments_TenantId_InvoiceId_Reference') CREATE UNIQUE INDEX IX_FeePayments_TenantId_InvoiceId_Reference ON dbo.FeePayments(TenantId, InvoiceId, Reference);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'dbo.LibraryBooks') AND name = N'IX_LibraryBooks_TenantId_Isbn') CREATE UNIQUE INDEX IX_LibraryBooks_TenantId_Isbn ON dbo.LibraryBooks(TenantId, Isbn);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'dbo.InventoryItems') AND name = N'IX_InventoryItems_TenantId_Sku') CREATE UNIQUE INDEX IX_InventoryItems_TenantId_Sku ON dbo.InventoryItems(TenantId, Sku);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'dbo.TransportVehicles') AND name = N'IX_TransportVehicles_TenantId_PlateNumber') CREATE UNIQUE INDEX IX_TransportVehicles_TenantId_PlateNumber ON dbo.TransportVehicles(TenantId, PlateNumber);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'dbo.MobileDevices') AND name = N'IX_MobileDevices_TenantId_ExpoPushToken') CREATE UNIQUE INDEX IX_MobileDevices_TenantId_ExpoPushToken ON dbo.MobileDevices(TenantId, ExpoPushToken);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'dbo.TransportTrips') AND name = N'IX_TransportTrips_TenantId_RouteId_TripDate_Direction') CREATE UNIQUE INDEX IX_TransportTrips_TenantId_RouteId_TripDate_Direction ON dbo.TransportTrips(TenantId, RouteId, TripDate, Direction);

COMMIT TRANSACTION;
PRINT 'Phase 15 tenant schema migration completed. All legacy records belong to tenant 1 (danesh-school).';
