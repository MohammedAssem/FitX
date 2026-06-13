-- =============================================================
-- Auth hardening — account lockout columns on Users (run once)
-- =============================================================

IF COL_LENGTH('dbo.Users', 'FailedLoginCount') IS NULL
BEGIN
    ALTER TABLE dbo.Users
        ADD FailedLoginCount INT NOT NULL CONSTRAINT DF_Users_FailedLoginCount DEFAULT(0);
END
GO

IF COL_LENGTH('dbo.Users', 'LockoutUntil') IS NULL
BEGIN
    ALTER TABLE dbo.Users
        ADD LockoutUntil DATETIME NULL;
END
GO

IF COL_LENGTH('dbo.Users', 'LastLoginAt') IS NULL
BEGIN
    ALTER TABLE dbo.Users
        ADD LastLoginAt DATETIME NULL;
END
GO

IF COL_LENGTH('dbo.Users', 'LastLoginIp') IS NULL
BEGIN
    ALTER TABLE dbo.Users
        ADD LastLoginIp NVARCHAR(64) NULL;
END
GO
