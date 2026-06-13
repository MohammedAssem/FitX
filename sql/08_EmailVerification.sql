-- =============================================================
-- Email verification — column on Users + dedicated token table (run once)
-- =============================================================

IF COL_LENGTH('dbo.Users', 'EmailVerifiedAt') IS NULL
BEGIN
    ALTER TABLE dbo.Users ADD EmailVerifiedAt DATETIME NULL;
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.tables WHERE name = 'EmailVerificationTokens')
BEGIN
    CREATE TABLE dbo.EmailVerificationTokens
    (
        Id          BIGINT IDENTITY(1,1) NOT NULL,
        UserId      BIGINT NOT NULL,
        Token       NVARCHAR(200) NOT NULL,
        ExpiresAt   DATETIME NOT NULL,
        UsedAt      DATETIME NULL,
        CreatedAt   DATETIME NOT NULL CONSTRAINT DF_EmailVer_CreatedAt DEFAULT(GETDATE()),
        CreatedByIp NVARCHAR(64) NULL,
        CONSTRAINT PK_EmailVerificationTokens PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_EmailVerificationTokens_Users
            FOREIGN KEY (UserId) REFERENCES dbo.Users(Id)
    );
    CREATE UNIQUE INDEX UX_EmailVer_Token  ON dbo.EmailVerificationTokens(Token);
    CREATE INDEX        IX_EmailVer_User   ON dbo.EmailVerificationTokens(UserId, CreatedAt DESC);
END
GO
