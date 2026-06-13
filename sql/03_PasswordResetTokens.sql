-- Run once against the FitCoatch database to enable password reset.
USE [FitCoatch];
GO

IF OBJECT_ID(N'dbo.PasswordResetTokens', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.PasswordResetTokens
    (
        Id         BIGINT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        UserId     BIGINT          NOT NULL,
        Token      NVARCHAR(200)   NOT NULL,
        ExpiresAt  DATETIME        NOT NULL,
        CreatedAt  DATETIME        NOT NULL CONSTRAINT DF_PasswordResetTokens_CreatedAt DEFAULT (GETDATE()),
        UsedAt     DATETIME        NULL,
        RequestIp  NVARCHAR(64)    NULL,
        CONSTRAINT FK_PasswordResetTokens_Users FOREIGN KEY (UserId) REFERENCES dbo.Users(Id) ON DELETE CASCADE
    );

    CREATE UNIQUE INDEX UX_PasswordResetTokens_Token ON dbo.PasswordResetTokens(Token);
    CREATE INDEX IX_PasswordResetTokens_UserId ON dbo.PasswordResetTokens(UserId);
END
GO
