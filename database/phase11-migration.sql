/* Danesh School Phase 11 - analytics query indexes
   No new tables are required. Run once against DaneshSchoolDb after phase 10. */
SET XACT_ABORT ON;
BEGIN TRANSACTION;
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_GradeRecords_CourseId_StudentId' AND object_id = OBJECT_ID(N'dbo.GradeRecords'))
    CREATE INDEX IX_GradeRecords_CourseId_StudentId ON dbo.GradeRecords(CourseId, StudentId) INCLUDE (Score, MaximumScore, Term);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_AttendanceRecords_AttendanceDate_Status' AND object_id = OBJECT_ID(N'dbo.AttendanceRecords'))
    CREATE INDEX IX_AttendanceRecords_AttendanceDate_Status ON dbo.AttendanceRecords(AttendanceDate, Status) INCLUDE (StudentId, ClassId);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_FeeInvoices_Status_DueDate' AND object_id = OBJECT_ID(N'dbo.FeeInvoices'))
    CREATE INDEX IX_FeeInvoices_Status_DueDate ON dbo.FeeInvoices(Status, DueDate) INCLUDE (StudentId, Currency);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Enrollments_ClassId_Status' AND object_id = OBJECT_ID(N'dbo.Enrollments'))
    CREATE INDEX IX_Enrollments_ClassId_Status ON dbo.Enrollments(ClassId, Status) INCLUDE (StudentId);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_EmployeeProfiles_IsActive' AND object_id = OBJECT_ID(N'dbo.EmployeeProfiles'))
    CREATE INDEX IX_EmployeeProfiles_IsActive ON dbo.EmployeeProfiles(IsActive) INCLUDE (UserId, Department, Position);
COMMIT TRANSACTION;
