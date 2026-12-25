/* Danesh School Phase 7 - Library and inventory */
SET XACT_ABORT ON;
BEGIN TRANSACTION;
IF OBJECT_ID(N'dbo.LibraryBooks', N'U') IS NULL
BEGIN
 CREATE TABLE dbo.LibraryBooks (
  Id int IDENTITY(1,1) NOT NULL CONSTRAINT PK_LibraryBooks PRIMARY KEY,
  CreatedAtUtc datetime2 NOT NULL CONSTRAINT DF_LibraryBooks_CreatedAtUtc DEFAULT SYSUTCDATETIME(),
  UpdatedAtUtc datetime2 NULL, Isbn nvarchar(30) NOT NULL, Title nvarchar(250) NOT NULL,
  Author nvarchar(180) NOT NULL, Category nvarchar(100) NOT NULL, Language nvarchar(10) NOT NULL,
  TotalCopies int NOT NULL, AvailableCopies int NOT NULL, IsActive bit NOT NULL CONSTRAINT DF_LibraryBooks_IsActive DEFAULT 1,
  CONSTRAINT UQ_LibraryBooks_Isbn UNIQUE(Isbn),
  CONSTRAINT CK_LibraryBooks_Copies CHECK(TotalCopies >= 0 AND AvailableCopies >= 0 AND AvailableCopies <= TotalCopies)
 );
END;
IF OBJECT_ID(N'dbo.BookLoans', N'U') IS NULL
BEGIN
 CREATE TABLE dbo.BookLoans (
  Id int IDENTITY(1,1) NOT NULL CONSTRAINT PK_BookLoans PRIMARY KEY,
  CreatedAtUtc datetime2 NOT NULL CONSTRAINT DF_BookLoans_CreatedAtUtc DEFAULT SYSUTCDATETIME(), UpdatedAtUtc datetime2 NULL,
  BookId int NOT NULL, StudentId int NOT NULL, BorrowedOn date NOT NULL, DueOn date NOT NULL, ReturnedOn date NULL,
  Status nvarchar(30) NOT NULL, IssuedByUserId int NOT NULL,
  CONSTRAINT FK_BookLoans_LibraryBooks FOREIGN KEY(BookId) REFERENCES dbo.LibraryBooks(Id),
  CONSTRAINT FK_BookLoans_Students FOREIGN KEY(StudentId) REFERENCES dbo.Students(Id),
  CONSTRAINT FK_BookLoans_Users FOREIGN KEY(IssuedByUserId) REFERENCES dbo.Users(Id),
  CONSTRAINT CK_BookLoans_Dates CHECK(DueOn >= BorrowedOn)
 );
 CREATE INDEX IX_BookLoans_StudentId_BookId_Status ON dbo.BookLoans(StudentId, BookId, Status);
END;
IF OBJECT_ID(N'dbo.InventoryItems', N'U') IS NULL
BEGIN
 CREATE TABLE dbo.InventoryItems (
  Id int IDENTITY(1,1) NOT NULL CONSTRAINT PK_InventoryItems PRIMARY KEY,
  CreatedAtUtc datetime2 NOT NULL CONSTRAINT DF_InventoryItems_CreatedAtUtc DEFAULT SYSUTCDATETIME(), UpdatedAtUtc datetime2 NULL,
  Sku nvarchar(50) NOT NULL, Name nvarchar(200) NOT NULL, Category nvarchar(100) NOT NULL, Unit nvarchar(30) NOT NULL,
  QuantityOnHand decimal(18,3) NOT NULL, ReorderLevel decimal(18,3) NOT NULL, UnitCost decimal(18,2) NOT NULL,
  IsActive bit NOT NULL CONSTRAINT DF_InventoryItems_IsActive DEFAULT 1,
  CONSTRAINT UQ_InventoryItems_Sku UNIQUE(Sku),
  CONSTRAINT CK_InventoryItems_NonNegative CHECK(QuantityOnHand >= 0 AND ReorderLevel >= 0 AND UnitCost >= 0)
 );
END;
IF OBJECT_ID(N'dbo.InventoryMovements', N'U') IS NULL
BEGIN
 CREATE TABLE dbo.InventoryMovements (
  Id int IDENTITY(1,1) NOT NULL CONSTRAINT PK_InventoryMovements PRIMARY KEY,
  CreatedAtUtc datetime2 NOT NULL CONSTRAINT DF_InventoryMovements_CreatedAtUtc DEFAULT SYSUTCDATETIME(), UpdatedAtUtc datetime2 NULL,
  ItemId int NOT NULL, MovementType nvarchar(30) NOT NULL, Quantity decimal(18,3) NOT NULL,
  BalanceAfter decimal(18,3) NOT NULL, Reference nvarchar(100) NOT NULL, Notes nvarchar(500) NULL, RecordedByUserId int NOT NULL,
  CONSTRAINT FK_InventoryMovements_Items FOREIGN KEY(ItemId) REFERENCES dbo.InventoryItems(Id),
  CONSTRAINT FK_InventoryMovements_Users FOREIGN KEY(RecordedByUserId) REFERENCES dbo.Users(Id),
  CONSTRAINT CK_InventoryMovements_Quantity CHECK(Quantity > 0)
 );
 CREATE INDEX IX_InventoryMovements_ItemId_CreatedAtUtc ON dbo.InventoryMovements(ItemId, CreatedAtUtc DESC);
END;
COMMIT TRANSACTION;
