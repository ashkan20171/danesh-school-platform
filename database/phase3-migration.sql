/*
  Danesh School Phase 3 additive schema update.
  Run once against an existing Phase 2 database before starting Phase 3.
  Fresh databases created by the updated application already contain these objects.
*/
IF COL_LENGTH('dbo.Students', 'UserId') IS NULL
    ALTER TABLE dbo.Students ADD UserId int NULL;
GO
IF COL_LENGTH('dbo.Teachers', 'UserId') IS NULL
    ALTER TABLE dbo.Teachers ADD UserId int NULL;
GO
IF OBJECT_ID('dbo.StudentGuardians', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.StudentGuardians (
        Id int IDENTITY(1,1) NOT NULL CONSTRAINT PK_StudentGuardians PRIMARY KEY,
        CreatedAtUtc datetime2 NOT NULL,
        UpdatedAtUtc datetime2 NULL,
        StudentId int NOT NULL,
        UserId int NOT NULL,
        Relationship nvarchar(max) NOT NULL CONSTRAINT DF_StudentGuardians_Relationship DEFAULT N'Parent',
        CONSTRAINT FK_StudentGuardians_Students_StudentId FOREIGN KEY (StudentId) REFERENCES dbo.Students(Id) ON DELETE CASCADE,
        CONSTRAINT FK_StudentGuardians_Users_UserId FOREIGN KEY (UserId) REFERENCES dbo.Users(Id) ON DELETE CASCADE
    );
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = 'FK_Students_Users_UserId')
    ALTER TABLE dbo.Students ADD CONSTRAINT FK_Students_Users_UserId FOREIGN KEY (UserId) REFERENCES dbo.Users(Id) ON DELETE SET NULL;
GO
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = 'FK_Teachers_Users_UserId')
    ALTER TABLE dbo.Teachers ADD CONSTRAINT FK_Teachers_Users_UserId FOREIGN KEY (UserId) REFERENCES dbo.Users(Id) ON DELETE SET NULL;
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_Students_UserId' AND object_id = OBJECT_ID('dbo.Students'))
    CREATE UNIQUE INDEX IX_Students_UserId ON dbo.Students(UserId) WHERE UserId IS NOT NULL;
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_Teachers_UserId' AND object_id = OBJECT_ID('dbo.Teachers'))
    CREATE UNIQUE INDEX IX_Teachers_UserId ON dbo.Teachers(UserId) WHERE UserId IS NOT NULL;
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_StudentGuardians_StudentId_UserId' AND object_id = OBJECT_ID('dbo.StudentGuardians'))
    CREATE UNIQUE INDEX IX_StudentGuardians_StudentId_UserId ON dbo.StudentGuardians(StudentId, UserId);
GO
