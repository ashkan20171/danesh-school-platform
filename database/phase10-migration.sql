/* Danesh School Phase 10 - HR & Payroll
   Run once on the Phase 9 database after taking a full backup.
   Requires Phase 3 through Phase 9 migrations to have been applied. */
SET XACT_ABORT ON;
BEGIN TRANSACTION;

IF OBJECT_ID(N'dbo.EmployeeProfiles', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.EmployeeProfiles (
        Id int IDENTITY(1,1) NOT NULL CONSTRAINT PK_EmployeeProfiles PRIMARY KEY,
        CreatedAtUtc datetime2 NOT NULL CONSTRAINT DF_EmployeeProfiles_CreatedAtUtc DEFAULT SYSUTCDATETIME(),
        UpdatedAtUtc datetime2 NULL,
        UserId int NOT NULL,
        EmployeeNumber nvarchar(40) NOT NULL,
        Department nvarchar(100) NOT NULL,
        Position nvarchar(120) NOT NULL,
        HireDate date NOT NULL,
        ContractType nvarchar(30) NOT NULL,
        MonthlyBaseSalary decimal(18,2) NOT NULL,
        Currency nvarchar(3) NOT NULL CONSTRAINT DF_EmployeeProfiles_Currency DEFAULT 'EUR',
        IsActive bit NOT NULL CONSTRAINT DF_EmployeeProfiles_IsActive DEFAULT 1,
        CONSTRAINT FK_EmployeeProfiles_Users FOREIGN KEY (UserId) REFERENCES dbo.Users(Id)
    );
    CREATE UNIQUE INDEX UX_EmployeeProfiles_UserId ON dbo.EmployeeProfiles(UserId);
    CREATE UNIQUE INDEX UX_EmployeeProfiles_EmployeeNumber ON dbo.EmployeeProfiles(EmployeeNumber);
    ALTER TABLE dbo.EmployeeProfiles ADD CONSTRAINT CK_EmployeeProfiles_Salary CHECK (MonthlyBaseSalary >= 0);
END;

IF OBJECT_ID(N'dbo.EmploymentContracts', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.EmploymentContracts (
        Id int IDENTITY(1,1) NOT NULL CONSTRAINT PK_EmploymentContracts PRIMARY KEY,
        CreatedAtUtc datetime2 NOT NULL CONSTRAINT DF_EmploymentContracts_CreatedAtUtc DEFAULT SYSUTCDATETIME(),
        UpdatedAtUtc datetime2 NULL,
        EmployeeId int NOT NULL,
        ContractNumber nvarchar(50) NOT NULL,
        ContractType nvarchar(30) NOT NULL,
        StartsOn date NOT NULL,
        EndsOn date NULL,
        MonthlySalary decimal(18,2) NOT NULL,
        Currency nvarchar(3) NOT NULL DEFAULT 'EUR',
        Status nvarchar(30) NOT NULL DEFAULT 'Active',
        CONSTRAINT FK_EmploymentContracts_EmployeeProfiles FOREIGN KEY (EmployeeId) REFERENCES dbo.EmployeeProfiles(Id) ON DELETE CASCADE,
        CONSTRAINT CK_EmploymentContracts_Dates CHECK (EndsOn IS NULL OR EndsOn >= StartsOn),
        CONSTRAINT CK_EmploymentContracts_Salary CHECK (MonthlySalary >= 0)
    );
    CREATE UNIQUE INDEX UX_EmploymentContracts_ContractNumber ON dbo.EmploymentContracts(ContractNumber);
END;

IF OBJECT_ID(N'dbo.StaffAttendances', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.StaffAttendances (
        Id int IDENTITY(1,1) NOT NULL CONSTRAINT PK_StaffAttendances PRIMARY KEY,
        CreatedAtUtc datetime2 NOT NULL CONSTRAINT DF_StaffAttendances_CreatedAtUtc DEFAULT SYSUTCDATETIME(),
        UpdatedAtUtc datetime2 NULL,
        EmployeeId int NOT NULL,
        AttendanceDate date NOT NULL,
        CheckInUtc datetime2 NULL,
        CheckOutUtc datetime2 NULL,
        Status nvarchar(30) NOT NULL DEFAULT 'Present',
        Notes nvarchar(500) NULL,
        CONSTRAINT FK_StaffAttendances_EmployeeProfiles FOREIGN KEY (EmployeeId) REFERENCES dbo.EmployeeProfiles(Id) ON DELETE CASCADE,
        CONSTRAINT CK_StaffAttendances_Times CHECK (CheckOutUtc IS NULL OR CheckInUtc IS NULL OR CheckOutUtc > CheckInUtc)
    );
    CREATE UNIQUE INDEX UX_StaffAttendances_Employee_Date ON dbo.StaffAttendances(EmployeeId, AttendanceDate);
END;

IF OBJECT_ID(N'dbo.EmployeeLeaveRequests', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.EmployeeLeaveRequests (
        Id int IDENTITY(1,1) NOT NULL CONSTRAINT PK_EmployeeLeaveRequests PRIMARY KEY,
        CreatedAtUtc datetime2 NOT NULL CONSTRAINT DF_EmployeeLeaveRequests_CreatedAtUtc DEFAULT SYSUTCDATETIME(),
        UpdatedAtUtc datetime2 NULL,
        EmployeeId int NOT NULL,
        LeaveType nvarchar(30) NOT NULL,
        StartsOn date NOT NULL,
        EndsOn date NOT NULL,
        RequestedDays decimal(7,2) NOT NULL,
        Reason nvarchar(1000) NOT NULL,
        Status nvarchar(30) NOT NULL DEFAULT 'Pending',
        ReviewedByUserId int NULL,
        ReviewedAtUtc datetime2 NULL,
        ReviewNote nvarchar(1000) NULL,
        CONSTRAINT FK_EmployeeLeaveRequests_EmployeeProfiles FOREIGN KEY (EmployeeId) REFERENCES dbo.EmployeeProfiles(Id) ON DELETE CASCADE,
        CONSTRAINT FK_EmployeeLeaveRequests_ReviewedBy FOREIGN KEY (ReviewedByUserId) REFERENCES dbo.Users(Id),
        CONSTRAINT CK_EmployeeLeaveRequests_Dates CHECK (EndsOn >= StartsOn),
        CONSTRAINT CK_EmployeeLeaveRequests_Days CHECK (RequestedDays > 0)
    );
    CREATE INDEX IX_EmployeeLeaveRequests_Employee_Status_Dates ON dbo.EmployeeLeaveRequests(EmployeeId, Status, StartsOn, EndsOn);
END;

IF OBJECT_ID(N'dbo.PayrollPeriods', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.PayrollPeriods (
        Id int IDENTITY(1,1) NOT NULL CONSTRAINT PK_PayrollPeriods PRIMARY KEY,
        CreatedAtUtc datetime2 NOT NULL CONSTRAINT DF_PayrollPeriods_CreatedAtUtc DEFAULT SYSUTCDATETIME(),
        UpdatedAtUtc datetime2 NULL,
        [Year] int NOT NULL,
        [Month] int NOT NULL,
        Status nvarchar(30) NOT NULL DEFAULT 'Draft',
        CreatedByUserId int NOT NULL,
        CONSTRAINT FK_PayrollPeriods_Users FOREIGN KEY (CreatedByUserId) REFERENCES dbo.Users(Id),
        CONSTRAINT CK_PayrollPeriods_YearMonth CHECK ([Year] BETWEEN 2000 AND 2200 AND [Month] BETWEEN 1 AND 12)
    );
    CREATE UNIQUE INDEX UX_PayrollPeriods_Year_Month ON dbo.PayrollPeriods([Year], [Month]);
END;

IF OBJECT_ID(N'dbo.PayrollSlips', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.PayrollSlips (
        Id int IDENTITY(1,1) NOT NULL CONSTRAINT PK_PayrollSlips PRIMARY KEY,
        CreatedAtUtc datetime2 NOT NULL CONSTRAINT DF_PayrollSlips_CreatedAtUtc DEFAULT SYSUTCDATETIME(),
        UpdatedAtUtc datetime2 NULL,
        PeriodId int NOT NULL,
        EmployeeId int NOT NULL,
        BaseSalary decimal(18,2) NOT NULL,
        Allowances decimal(18,2) NOT NULL DEFAULT 0,
        Deductions decimal(18,2) NOT NULL DEFAULT 0,
        GrossPay decimal(18,2) NOT NULL,
        NetPay decimal(18,2) NOT NULL,
        Currency nvarchar(3) NOT NULL,
        PaidAtUtc datetime2 NULL,
        PaymentReference nvarchar(100) NULL,
        CONSTRAINT FK_PayrollSlips_PayrollPeriods FOREIGN KEY (PeriodId) REFERENCES dbo.PayrollPeriods(Id) ON DELETE CASCADE,
        CONSTRAINT FK_PayrollSlips_EmployeeProfiles FOREIGN KEY (EmployeeId) REFERENCES dbo.EmployeeProfiles(Id),
        CONSTRAINT CK_PayrollSlips_Amounts CHECK (BaseSalary >= 0 AND Allowances >= 0 AND Deductions >= 0 AND GrossPay >= 0 AND NetPay >= 0 AND GrossPay = BaseSalary + Allowances AND NetPay = GrossPay - Deductions)
    );
    CREATE UNIQUE INDEX UX_PayrollSlips_Period_Employee ON dbo.PayrollSlips(PeriodId, EmployeeId);
END;

COMMIT TRANSACTION;
