-- Run this once against the FitCoatch database to enable JWT refresh tokens.
USE [FitCoatch];
GO

IF OBJECT_ID(N'dbo.RefreshTokens', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.RefreshTokens
    (
        Id              BIGINT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        UserId          BIGINT          NOT NULL,
        Token           NVARCHAR(500)   NOT NULL,
        ExpiresAt       DATETIME        NOT NULL,
        CreatedAt       DATETIME        NOT NULL CONSTRAINT DF_RefreshTokens_CreatedAt DEFAULT (GETDATE()),
        RevokedAt       DATETIME        NULL,
        ReplacedByToken NVARCHAR(500)   NULL,
        CreatedByIp     NVARCHAR(64)    NULL,
        CONSTRAINT FK_RefreshTokens_Users FOREIGN KEY (UserId) REFERENCES dbo.Users(Id) ON DELETE CASCADE
    );

    CREATE UNIQUE INDEX UX_RefreshTokens_Token ON dbo.RefreshTokens(Token);
    CREATE INDEX IX_RefreshTokens_UserId ON dbo.RefreshTokens(UserId);
END
GO
