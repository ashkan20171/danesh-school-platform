/* Danesh School Phase 8 - Communications. Run once after Phase 7 migration. */
IF OBJECT_ID(N'dbo.SchoolNotifications', N'U') IS NULL
BEGIN
 CREATE TABLE dbo.SchoolNotifications (
  Id int IDENTITY(1,1) NOT NULL CONSTRAINT PK_SchoolNotifications PRIMARY KEY,
  UserId int NOT NULL,
  Title nvarchar(200) NOT NULL,
  Body nvarchar(2000) NOT NULL,
  Category nvarchar(40) NOT NULL CONSTRAINT DF_SchoolNotifications_Category DEFAULT N'General',
  TargetUrl nvarchar(500) NULL,
  ReadAtUtc datetime2 NULL,
  CreatedAtUtc datetime2 NOT NULL CONSTRAINT DF_SchoolNotifications_Created DEFAULT SYSUTCDATETIME(),
  UpdatedAtUtc datetime2 NULL,
  CONSTRAINT FK_SchoolNotifications_Users_UserId FOREIGN KEY(UserId) REFERENCES dbo.Users(Id) ON DELETE CASCADE
 );
 CREATE INDEX IX_SchoolNotifications_UserId_ReadAtUtc_CreatedAtUtc ON dbo.SchoolNotifications(UserId,ReadAtUtc,CreatedAtUtc DESC);
END;
IF OBJECT_ID(N'dbo.SchoolMessages', N'U') IS NULL
BEGIN
 CREATE TABLE dbo.SchoolMessages (
  Id int IDENTITY(1,1) NOT NULL CONSTRAINT PK_SchoolMessages PRIMARY KEY,
  SenderUserId int NOT NULL,
  RecipientUserId int NOT NULL,
  Subject nvarchar(200) NOT NULL,
  Body nvarchar(5000) NOT NULL,
  ReadAtUtc datetime2 NULL,
  CreatedAtUtc datetime2 NOT NULL CONSTRAINT DF_SchoolMessages_Created DEFAULT SYSUTCDATETIME(),
  UpdatedAtUtc datetime2 NULL,
  CONSTRAINT FK_SchoolMessages_Users_Sender FOREIGN KEY(SenderUserId) REFERENCES dbo.Users(Id),
  CONSTRAINT FK_SchoolMessages_Users_Recipient FOREIGN KEY(RecipientUserId) REFERENCES dbo.Users(Id)
 );
 CREATE INDEX IX_SchoolMessages_RecipientUserId_ReadAtUtc_CreatedAtUtc ON dbo.SchoolMessages(RecipientUserId,ReadAtUtc,CreatedAtUtc DESC);
 CREATE INDEX IX_SchoolMessages_SenderUserId_CreatedAtUtc ON dbo.SchoolMessages(SenderUserId,CreatedAtUtc DESC);
END;
IF OBJECT_ID(N'dbo.SchoolAnnouncements', N'U') IS NULL
BEGIN
 CREATE TABLE dbo.SchoolAnnouncements (
  Id int IDENTITY(1,1) NOT NULL CONSTRAINT PK_SchoolAnnouncements PRIMARY KEY,
  CreatedByUserId int NOT NULL,
  TitleFa nvarchar(200) NOT NULL,
  TitleEn nvarchar(200) NOT NULL,
  BodyFa nvarchar(4000) NOT NULL,
  BodyEn nvarchar(4000) NOT NULL,
  TargetRole nvarchar(30) NOT NULL CONSTRAINT DF_SchoolAnnouncements_Target DEFAULT N'All',
  IsPublished bit NOT NULL CONSTRAINT DF_SchoolAnnouncements_Published DEFAULT 0,
  PublishedAtUtc datetime2 NULL,
  CreatedAtUtc datetime2 NOT NULL CONSTRAINT DF_SchoolAnnouncements_Created DEFAULT SYSUTCDATETIME(),
  UpdatedAtUtc datetime2 NULL,
  CONSTRAINT FK_SchoolAnnouncements_Users_CreatedBy FOREIGN KEY(CreatedByUserId) REFERENCES dbo.Users(Id)
 );
 CREATE INDEX IX_SchoolAnnouncements_IsPublished_PublishedAtUtc ON dbo.SchoolAnnouncements(IsPublished,PublishedAtUtc DESC);
END;
