-- =============================================================
-- AuditLogs — who did what, on which entity, when (run once)
-- =============================================================

IF NOT EXISTS (SELECT 1 FROM sys.tables WHERE name = 'AuditLogs')
BEGIN
    CREATE TABLE dbo.AuditLogs
    (
        Id            BIGINT IDENTITY(1,1) NOT NULL,
        UserId        BIGINT NULL,                       -- actor; null for system / unauthenticated
        UserName      NVARCHAR(300) NULL,                -- snapshot so a future user rename doesn't lie
        UserRole      NVARCHAR(50) NULL,                 -- snapshot at the time of action
        GymId         BIGINT NULL,                       -- tenant scope at the time of action
        Action        NVARCHAR(100) NOT NULL,            -- e.g. "MealPlan.Delete", "User.RoleChange"
        EntityType    NVARCHAR(100) NULL,                -- "MealPlan", "User", "WorkoutPlan", ...
        EntityId      BIGINT NULL,                       -- the affected row's id
        Details       NVARCHAR(MAX) NULL,                -- JSON payload — before/after, params, etc.
        Ip            NVARCHAR(64) NULL,
        UserAgent     NVARCHAR(500) NULL,
        TraceId       NVARCHAR(100) NULL,                -- correlates to Serilog request log
        CreatedAt     DATETIME NOT NULL CONSTRAINT DF_AuditLogs_CreatedAt DEFAULT(GETDATE()),
        CONSTRAINT PK_AuditLogs PRIMARY KEY CLUSTERED (Id)
        -- No FK to Users — we want the row to survive if the user is later deleted.
    );
    CREATE INDEX IX_AuditLogs_CreatedAt   ON dbo.AuditLogs(CreatedAt DESC);
    CREATE INDEX IX_AuditLogs_User        ON dbo.AuditLogs(UserId, CreatedAt DESC);
    CREATE INDEX IX_AuditLogs_Entity      ON dbo.AuditLogs(EntityType, EntityId);
    CREATE INDEX IX_AuditLogs_Gym         ON dbo.AuditLogs(GymId, CreatedAt DESC);
END
GO
