/* Run once against the existing DaneshSchoolDb created in Phase 2/3. */
IF OBJECT_ID(N'dbo.Exams', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Exams (
        Id int IDENTITY(1,1) NOT NULL CONSTRAINT PK_Exams PRIMARY KEY,
        TitleFa nvarchar(300) NOT NULL, TitleEn nvarchar(300) NOT NULL, Description nvarchar(max) NULL,
        CourseId int NOT NULL, ClassId int NOT NULL, CreatedByUserId int NOT NULL,
        StartsAtUtc datetime2 NOT NULL, EndsAtUtc datetime2 NOT NULL,
        DurationMinutes int NOT NULL CONSTRAINT DF_Exams_Duration DEFAULT 60,
        MaximumAttempts int NOT NULL CONSTRAINT DF_Exams_Attempts DEFAULT 1,
        MaximumScore decimal(7,2) NOT NULL CONSTRAINT DF_Exams_MaxScore DEFAULT 20,
        Status nvarchar(30) NOT NULL CONSTRAINT DF_Exams_Status DEFAULT N'Draft',
        CreatedAtUtc datetime2 NOT NULL CONSTRAINT DF_Exams_Created DEFAULT SYSUTCDATETIME(), UpdatedAtUtc datetime2 NULL,
        CONSTRAINT FK_Exams_Courses FOREIGN KEY (CourseId) REFERENCES dbo.Courses(Id),
        CONSTRAINT FK_Exams_Classes FOREIGN KEY (ClassId) REFERENCES dbo.Classes(Id),
        CONSTRAINT FK_Exams_Users FOREIGN KEY (CreatedByUserId) REFERENCES dbo.Users(Id)
    );
END;
IF OBJECT_ID(N'dbo.ExamQuestions', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.ExamQuestions (
        Id int IDENTITY(1,1) NOT NULL CONSTRAINT PK_ExamQuestions PRIMARY KEY,
        ExamId int NOT NULL, TextFa nvarchar(max) NOT NULL, TextEn nvarchar(max) NOT NULL,
        Type nvarchar(30) NOT NULL, Score decimal(7,2) NOT NULL, SortOrder int NOT NULL,
        CreatedAtUtc datetime2 NOT NULL CONSTRAINT DF_ExamQuestions_Created DEFAULT SYSUTCDATETIME(), UpdatedAtUtc datetime2 NULL,
        CONSTRAINT FK_ExamQuestions_Exams FOREIGN KEY (ExamId) REFERENCES dbo.Exams(Id) ON DELETE CASCADE
    );
END;
IF OBJECT_ID(N'dbo.ExamOptions', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.ExamOptions (
        Id int IDENTITY(1,1) NOT NULL CONSTRAINT PK_ExamOptions PRIMARY KEY,
        QuestionId int NOT NULL, TextFa nvarchar(1000) NOT NULL, TextEn nvarchar(1000) NOT NULL, IsCorrect bit NOT NULL,
        CreatedAtUtc datetime2 NOT NULL CONSTRAINT DF_ExamOptions_Created DEFAULT SYSUTCDATETIME(), UpdatedAtUtc datetime2 NULL,
        CONSTRAINT FK_ExamOptions_ExamQuestions FOREIGN KEY (QuestionId) REFERENCES dbo.ExamQuestions(Id) ON DELETE CASCADE
    );
END;
IF OBJECT_ID(N'dbo.ExamAttempts', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.ExamAttempts (
        Id int IDENTITY(1,1) NOT NULL CONSTRAINT PK_ExamAttempts PRIMARY KEY,
        ExamId int NOT NULL, StudentId int NOT NULL, StartedAtUtc datetime2 NOT NULL, SubmittedAtUtc datetime2 NULL,
        Score decimal(7,2) NOT NULL, MaximumScore decimal(7,2) NOT NULL, Status nvarchar(30) NOT NULL,
        CreatedAtUtc datetime2 NOT NULL CONSTRAINT DF_ExamAttempts_Created DEFAULT SYSUTCDATETIME(), UpdatedAtUtc datetime2 NULL,
        CONSTRAINT FK_ExamAttempts_Exams FOREIGN KEY (ExamId) REFERENCES dbo.Exams(Id),
        CONSTRAINT FK_ExamAttempts_Students FOREIGN KEY (StudentId) REFERENCES dbo.Students(Id)
    );
    CREATE INDEX IX_ExamAttempts_ExamId_StudentId_CreatedAtUtc ON dbo.ExamAttempts(ExamId, StudentId, CreatedAtUtc);
END;
IF OBJECT_ID(N'dbo.ExamAnswers', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.ExamAnswers (
        Id int IDENTITY(1,1) NOT NULL CONSTRAINT PK_ExamAnswers PRIMARY KEY,
        AttemptId int NOT NULL, QuestionId int NOT NULL, SelectedOptionId int NULL, TextAnswer nvarchar(max) NULL,
        AwardedScore decimal(7,2) NOT NULL, IsManuallyGraded bit NOT NULL,
        CreatedAtUtc datetime2 NOT NULL CONSTRAINT DF_ExamAnswers_Created DEFAULT SYSUTCDATETIME(), UpdatedAtUtc datetime2 NULL,
        CONSTRAINT FK_ExamAnswers_ExamAttempts FOREIGN KEY (AttemptId) REFERENCES dbo.ExamAttempts(Id) ON DELETE CASCADE,
        CONSTRAINT FK_ExamAnswers_ExamQuestions FOREIGN KEY (QuestionId) REFERENCES dbo.ExamQuestions(Id),
        CONSTRAINT FK_ExamAnswers_ExamOptions FOREIGN KEY (SelectedOptionId) REFERENCES dbo.ExamOptions(Id) ON DELETE SET NULL
    );
    CREATE UNIQUE INDEX IX_ExamAnswers_AttemptId_QuestionId ON dbo.ExamAnswers(AttemptId, QuestionId);
END;
GO
