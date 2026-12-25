/* Danesh School Phase 5 - fee invoicing and payment ledger
   Run once against DaneshSchoolDb after phase3 and phase4 migrations.
   Back up the database before applying. */
IF OBJECT_ID(N'dbo.FeeInvoices', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.FeeInvoices (
        Id int IDENTITY(1,1) NOT NULL CONSTRAINT PK_FeeInvoices PRIMARY KEY,
        InvoiceNumber nvarchar(40) NOT NULL,
        StudentId int NOT NULL,
        IssueDate date NOT NULL,
        DueDate date NOT NULL,
        Currency nvarchar(3) NOT NULL CONSTRAINT DF_FeeInvoices_Currency DEFAULT N'EUR',
        Status nvarchar(30) NOT NULL CONSTRAINT DF_FeeInvoices_Status DEFAULT N'Issued',
        Notes nvarchar(max) NULL,
        CreatedByUserId int NOT NULL,
        CreatedAtUtc datetime2 NOT NULL,
        UpdatedAtUtc datetime2 NULL,
        CONSTRAINT FK_FeeInvoices_Students_StudentId FOREIGN KEY (StudentId) REFERENCES dbo.Students(Id),
        CONSTRAINT FK_FeeInvoices_Users_CreatedByUserId FOREIGN KEY (CreatedByUserId) REFERENCES dbo.Users(Id)
    );
    CREATE UNIQUE INDEX IX_FeeInvoices_InvoiceNumber ON dbo.FeeInvoices(InvoiceNumber);
    CREATE INDEX IX_FeeInvoices_StudentId_IssueDate ON dbo.FeeInvoices(StudentId, IssueDate DESC);
END;
GO
IF OBJECT_ID(N'dbo.FeeInvoiceLines', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.FeeInvoiceLines (
        Id int IDENTITY(1,1) NOT NULL CONSTRAINT PK_FeeInvoiceLines PRIMARY KEY,
        InvoiceId int NOT NULL,
        Description nvarchar(250) NOT NULL,
        Quantity decimal(10,2) NOT NULL,
        UnitPrice decimal(18,2) NOT NULL,
        Amount decimal(18,2) NOT NULL,
        CreatedAtUtc datetime2 NOT NULL,
        UpdatedAtUtc datetime2 NULL,
        CONSTRAINT FK_FeeInvoiceLines_FeeInvoices_InvoiceId FOREIGN KEY (InvoiceId) REFERENCES dbo.FeeInvoices(Id) ON DELETE CASCADE
    );
    CREATE INDEX IX_FeeInvoiceLines_InvoiceId ON dbo.FeeInvoiceLines(InvoiceId);
END;
GO
IF OBJECT_ID(N'dbo.FeePayments', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.FeePayments (
        Id int IDENTITY(1,1) NOT NULL CONSTRAINT PK_FeePayments PRIMARY KEY,
        InvoiceId int NOT NULL,
        Amount decimal(18,2) NOT NULL,
        PaidAtUtc datetime2 NOT NULL,
        Method nvarchar(40) NOT NULL,
        Reference nvarchar(100) NOT NULL,
        Status nvarchar(30) NOT NULL CONSTRAINT DF_FeePayments_Status DEFAULT N'Confirmed',
        RecordedByUserId int NOT NULL,
        Notes nvarchar(max) NULL,
        CreatedAtUtc datetime2 NOT NULL,
        UpdatedAtUtc datetime2 NULL,
        CONSTRAINT FK_FeePayments_FeeInvoices_InvoiceId FOREIGN KEY (InvoiceId) REFERENCES dbo.FeeInvoices(Id),
        CONSTRAINT FK_FeePayments_Users_RecordedByUserId FOREIGN KEY (RecordedByUserId) REFERENCES dbo.Users(Id)
    );
    CREATE UNIQUE INDEX IX_FeePayments_InvoiceId_Reference ON dbo.FeePayments(InvoiceId, Reference);
    CREATE INDEX IX_FeePayments_PaidAtUtc ON dbo.FeePayments(PaidAtUtc DESC);
END;
GO
