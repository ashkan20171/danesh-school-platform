/* Danesh School Phase 21 - Personalized Learning & AI Tutor
   Apply once to an existing Phase 20 database after taking a verified backup.
   Fresh databases created from the current EF model already contain these tables. */
IF OBJECT_ID(N'dbo.LearningKnowledgeDocuments', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.LearningKnowledgeDocuments (
        Id int IDENTITY(1,1) NOT NULL CONSTRAINT PK_LearningKnowledgeDocuments PRIMARY KEY,
        TenantId int NOT NULL,
        CourseId int NULL,
        Title nvarchar(200) NOT NULL,
        GradeLevel nvarchar(40) NOT NULL CONSTRAINT DF_LearningKnowledgeDocuments_GradeLevel DEFAULT N'',
        Language nvarchar(2) NOT NULL CONSTRAINT DF_LearningKnowledgeDocuments_Language DEFAULT N'fa',
        Content nvarchar(max) NOT NULL,
        IsApproved bit NOT NULL CONSTRAINT DF_LearningKnowledgeDocuments_IsApproved DEFAULT 0,
        CreatedByUserId int NOT NULL,
        ApprovedAtUtc datetime2 NULL,
        CreatedAtUtc datetime2 NOT NULL CONSTRAINT DF_LearningKnowledgeDocuments_CreatedAt DEFAULT SYSUTCDATETIME(),
        UpdatedAtUtc datetime2 NULL,
        CONSTRAINT FK_LearningKnowledgeDocuments_Courses FOREIGN KEY (CourseId) REFERENCES dbo.Courses(Id) ON DELETE SET NULL
    );
    CREATE INDEX IX_LearningKnowledgeDocuments_TenantId_IsApproved_CourseId_GradeLevel ON dbo.LearningKnowledgeDocuments(TenantId, IsApproved, CourseId, GradeLevel);
END;

IF OBJECT_ID(N'dbo.PersonalizedLearningPlans', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.PersonalizedLearningPlans (
        Id int IDENTITY(1,1) NOT NULL CONSTRAINT PK_PersonalizedLearningPlans PRIMARY KEY,
        TenantId int NOT NULL,
        StudentId int NOT NULL,
        CreatedByUserId int NOT NULL,
        Title nvarchar(200) NOT NULL,
        FocusSummary nvarchar(2000) NOT NULL,
        GoalsJson nvarchar(max) NOT NULL,
        Status nvarchar(30) NOT NULL CONSTRAINT DF_PersonalizedLearningPlans_Status DEFAULT N'Active',
        ReviewOn date NOT NULL,
        CreatedAtUtc datetime2 NOT NULL CONSTRAINT DF_PersonalizedLearningPlans_CreatedAt DEFAULT SYSUTCDATETIME(),
        UpdatedAtUtc datetime2 NULL,
        CONSTRAINT FK_PersonalizedLearningPlans_Students FOREIGN KEY (StudentId) REFERENCES dbo.Students(Id) ON DELETE NO ACTION
    );
    CREATE INDEX IX_PersonalizedLearningPlans_TenantId_StudentId_Status_CreatedAtUtc ON dbo.PersonalizedLearningPlans(TenantId, StudentId, Status, CreatedAtUtc DESC);
END;

IF OBJECT_ID(N'dbo.LearningExercises', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.LearningExercises (
        Id int IDENTITY(1,1) NOT NULL CONSTRAINT PK_LearningExercises PRIMARY KEY,
        TenantId int NOT NULL,
        StudentId int NOT NULL,
        CourseId int NULL,
        CreatedByUserId int NOT NULL,
        Title nvarchar(200) NOT NULL,
        Language nvarchar(2) NOT NULL CONSTRAINT DF_LearningExercises_Language DEFAULT N'fa',
        Difficulty nvarchar(30) NOT NULL CONSTRAINT DF_LearningExercises_Difficulty DEFAULT N'Foundational',
        QuestionsJson nvarchar(max) NOT NULL,
        Status nvarchar(30) NOT NULL CONSTRAINT DF_LearningExercises_Status DEFAULT N'Assigned',
        DueAtUtc datetime2 NULL,
        CreatedAtUtc datetime2 NOT NULL CONSTRAINT DF_LearningExercises_CreatedAt DEFAULT SYSUTCDATETIME(),
        UpdatedAtUtc datetime2 NULL,
        CONSTRAINT FK_LearningExercises_Students FOREIGN KEY (StudentId) REFERENCES dbo.Students(Id) ON DELETE NO ACTION,
        CONSTRAINT FK_LearningExercises_Courses FOREIGN KEY (CourseId) REFERENCES dbo.Courses(Id) ON DELETE SET NULL
    );
    CREATE INDEX IX_LearningExercises_TenantId_StudentId_Status_CreatedAtUtc ON dbo.LearningExercises(TenantId, StudentId, Status, CreatedAtUtc DESC);
END;

IF OBJECT_ID(N'dbo.LearningSubmissions', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.LearningSubmissions (
        Id int IDENTITY(1,1) NOT NULL CONSTRAINT PK_LearningSubmissions PRIMARY KEY,
        TenantId int NOT NULL,
        ExerciseId int NOT NULL,
        StudentId int NOT NULL,
        AnswersJson nvarchar(max) NOT NULL,
        AiFeedback nvarchar(4000) NULL,
        TeacherFeedback nvarchar(4000) NULL,
        TeacherScore decimal(6,2) NULL,
        ReviewedByUserId int NULL,
        SubmittedAtUtc datetime2 NULL,
        ReviewedAtUtc datetime2 NULL,
        Status nvarchar(30) NOT NULL CONSTRAINT DF_LearningSubmissions_Status DEFAULT N'Submitted',
        CreatedAtUtc datetime2 NOT NULL CONSTRAINT DF_LearningSubmissions_CreatedAt DEFAULT SYSUTCDATETIME(),
        UpdatedAtUtc datetime2 NULL,
        CONSTRAINT FK_LearningSubmissions_Exercises FOREIGN KEY (ExerciseId) REFERENCES dbo.LearningExercises(Id) ON DELETE NO ACTION,
        CONSTRAINT FK_LearningSubmissions_Students FOREIGN KEY (StudentId) REFERENCES dbo.Students(Id) ON DELETE NO ACTION,
        CONSTRAINT CK_LearningSubmissions_TeacherScore CHECK (TeacherScore IS NULL OR (TeacherScore >= 0 AND TeacherScore <= 100))
    );
    CREATE UNIQUE INDEX IX_LearningSubmissions_TenantId_ExerciseId_StudentId ON dbo.LearningSubmissions(TenantId, ExerciseId, StudentId);
    CREATE INDEX IX_LearningSubmissions_TenantId_Status_SubmittedAtUtc ON dbo.LearningSubmissions(TenantId, Status, SubmittedAtUtc);
END;

IF OBJECT_ID(N'dbo.AccessPermissions', N'U') IS NOT NULL
BEGIN
    IF NOT EXISTS (SELECT 1 FROM dbo.AccessPermissions WHERE Code = N'learning.manage')
        INSERT dbo.AccessPermissions(Code, Module, Action, NameFa, NameEn) VALUES (N'learning.manage', N'learning', N'manage', N'مدیریت محتوای یادگیری', N'Manage learning content');
    IF NOT EXISTS (SELECT 1 FROM dbo.AccessPermissions WHERE Code = N'learning.review')
        INSERT dbo.AccessPermissions(Code, Module, Action, NameFa, NameEn) VALUES (N'learning.review', N'learning', N'review', N'بازبینی تمرین‌های یادگیری', N'Review learning submissions');
END;
