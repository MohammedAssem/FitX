-- Run once against the FitCoatch database to enable the Contact Us inbox.
-- Replaces the older ContactMessages table — drop that one first if it exists.
USE [FitCoatch];
GO

IF OBJECT_ID(N'dbo.ContactUs', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.ContactUs
    (
        Id            BIGINT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        GymId         BIGINT          NULL,
        GymName       NVARCHAR(150)   NULL,
        FullName      NVARCHAR(150)   NOT NULL,
        Email         NVARCHAR(150)   NULL,
        PhoneNumber   NVARCHAR(40)    NULL,
        Subject       NVARCHAR(200)   NULL,
        Message       NVARCHAR(MAX)   NOT NULL,
        IsRead        BIT             NOT NULL CONSTRAINT DF_ContactUs_IsRead DEFAULT (0),
        IsHandled     BIT             NOT NULL CONSTRAINT DF_ContactUs_IsHandled DEFAULT (0),
        CreatedAt     DATETIME        NOT NULL CONSTRAINT DF_ContactUs_CreatedAt DEFAULT (GETDATE()),
        HandledAt     DATETIME        NULL,
        HandledByName NVARCHAR(150)   NULL
    );

    CREATE INDEX IX_ContactUs_CreatedAt ON dbo.ContactUs(CreatedAt DESC);
    CREATE INDEX IX_ContactUs_GymId     ON dbo.ContactUs(GymId);
    CREATE INDEX IX_ContactUs_Email     ON dbo.ContactUs(Email);
    CREATE INDEX IX_ContactUs_Unread    ON dbo.ContactUs(IsRead, IsHandled);
END
GO

-- Optional: drop the older ContactMessages table once you've migrated any data.
-- IF OBJECT_ID(N'dbo.ContactMessages', N'U') IS NOT NULL DROP TABLE dbo.ContactMessages;
-- GO
