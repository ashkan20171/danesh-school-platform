-- Danesh School Phase 12: AI assistant usage audit (stores metadata only; never stores prompts or answers).
IF OBJECT_ID(N'dbo.AiInteractions', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.AiInteractions (
        Id INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_AiInteractions PRIMARY KEY,
        UserId INT NOT NULL,
        Role NVARCHAR(30) NOT NULL,
        Provider NVARCHAR(40) NOT NULL CONSTRAINT DF_AiInteractions_Provider DEFAULT N'OpenAICompatible',
        Model NVARCHAR(120) NOT NULL,
        PromptLength INT NOT NULL,
        ResponseLength INT NOT NULL,
        Status NVARCHAR(30) NOT NULL,
        CreatedAtUtc DATETIME2 NOT NULL CONSTRAINT DF_AiInteractions_CreatedAtUtc DEFAULT SYSUTCDATETIME(),
        UpdatedAtUtc DATETIME2 NULL,
        CONSTRAINT FK_AiInteractions_Users_UserId FOREIGN KEY (UserId) REFERENCES dbo.Users(Id) ON DELETE NO ACTION
    );
    CREATE INDEX IX_AiInteractions_UserId_CreatedAtUtc ON dbo.AiInteractions(UserId, CreatedAtUtc);
END;
GO
