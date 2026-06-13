-- Run once against the FitCoatch database to enable the Contact Us inbox.
USE [FitCoatch];
GO

IF OBJECT_ID(N'dbo.ContactMessages', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.ContactMessages
    (
        Id          BIGINT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        GymId       BIGINT          NULL,
        FullName    NVARCHAR(150)   NOT NULL,
        Email       NVARCHAR(150)   NULL,
        PhoneNumber NVARCHAR(40)    NULL,
        Subject     NVARCHAR(200)   NULL,
        Message     NVARCHAR(MAX)   NOT NULL,
        IsRead      BIT             NOT NULL CONSTRAINT DF_ContactMessages_IsRead DEFAULT (0),
        IsHandled   BIT             NOT NULL CONSTRAINT DF_ContactMessages_IsHandled DEFAULT (0),
        CreatedAt   DATETIME        NOT NULL CONSTRAINT DF_ContactMessages_CreatedAt DEFAULT (GETDATE()),
        HandledAt   DATETIME        NULL,
        HandledByUserId BIGINT      NULL,
        CONSTRAINT FK_ContactMessages_Gyms  FOREIGN KEY (GymId)           REFERENCES dbo.Gyms(Id)  ON DELETE SET NULL,
        CONSTRAINT FK_ContactMessages_Users FOREIGN KEY (HandledByUserId) REFERENCES dbo.Users(Id) ON DELETE SET NULL
    );

    CREATE INDEX IX_ContactMessages_CreatedAt ON dbo.ContactMessages(CreatedAt DESC);
    CREATE INDEX IX_ContactMessages_GymId     ON dbo.ContactMessages(GymId);
    CREATE INDEX IX_ContactMessages_Unread    ON dbo.ContactMessages(IsRead, IsHandled);
END
GO
