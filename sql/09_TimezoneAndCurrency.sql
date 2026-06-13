-- =============================================================
-- Multi-region foundations (run once)
-- =============================================================
-- TimeZone is the trainee's IANA tz string (e.g. "Africa/Cairo", "America/Los_Angeles").
-- We default to "UTC" for existing rows; new rows should pass the user's local tz
-- captured at registration time from Intl.DateTimeFormat().resolvedOptions().timeZone.
IF COL_LENGTH('dbo.Users', 'TimeZone') IS NULL
BEGIN
    ALTER TABLE dbo.Users
        ADD TimeZone NVARCHAR(64) NOT NULL CONSTRAINT DF_Users_TimeZone DEFAULT('UTC');
END
GO

-- ISO 4217 three-letter currency code on each subscription. Defaults to USD
-- so historic rows aren't NULL; the price is stored as a decimal regardless.
IF COL_LENGTH('dbo.Subscriptions', 'Currency') IS NULL
BEGIN
    ALTER TABLE dbo.Subscriptions
        ADD Currency CHAR(3) NOT NULL CONSTRAINT DF_Subs_Currency DEFAULT('USD');
END
GO
