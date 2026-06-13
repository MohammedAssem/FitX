-- =============================================================
-- Per-set programming + logging (run once against FitCoatch DB)
-- =============================================================
-- Adds two tables:
--   WorkoutExerciseSets       — coach's per-set prescription (e.g. set 1 = 30kg, set 2 = 50kg, set 3 = 60kg)
--   WorkoutExerciseSetLogs    — trainee's per-set actuals during the workout
-- The existing single WorkoutExercises.Weight stays as a "regular weight" fallback when no per-set rows exist.

IF NOT EXISTS (SELECT 1 FROM sys.tables WHERE name = 'WorkoutExerciseSets')
BEGIN
    CREATE TABLE dbo.WorkoutExerciseSets (
        Id                BIGINT IDENTITY(1,1) NOT NULL,
        WorkoutExerciseId BIGINT NOT NULL,
        SetNumber         INT    NOT NULL,
        TargetReps        INT    NULL,
        TargetWeight      DECIMAL(10, 2) NULL,
        Notes             NVARCHAR(500) NULL,
        CONSTRAINT PK_WorkoutExerciseSets PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_WorkoutExerciseSets_WorkoutExercises
            FOREIGN KEY (WorkoutExerciseId) REFERENCES dbo.WorkoutExercises(Id),
        CONSTRAINT UQ_WorkoutExerciseSets_WE_SetNumber
            UNIQUE (WorkoutExerciseId, SetNumber)
    );
    CREATE INDEX IX_WorkoutExerciseSets_WE ON dbo.WorkoutExerciseSets(WorkoutExerciseId);
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.tables WHERE name = 'WorkoutExerciseSetLogs')
BEGIN
    CREATE TABLE dbo.WorkoutExerciseSetLogs (
        Id                BIGINT IDENTITY(1,1) NOT NULL,
        GymId             BIGINT NOT NULL,
        TraineeId         BIGINT NOT NULL,
        WorkoutExerciseId BIGINT NOT NULL,
        SetNumber         INT    NOT NULL,
        ActualReps        INT    NULL,
        ActualWeight      DECIMAL(10, 2) NULL,
        Completed         BIT    NOT NULL CONSTRAINT DF_WESetLogs_Completed DEFAULT(0),
        LoggedAt          DATETIME NOT NULL CONSTRAINT DF_WESetLogs_LoggedAt DEFAULT(GETDATE()),
        CONSTRAINT PK_WorkoutExerciseSetLogs PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_WESetLogs_WorkoutExercises
            FOREIGN KEY (WorkoutExerciseId) REFERENCES dbo.WorkoutExercises(Id),
        CONSTRAINT FK_WESetLogs_Trainees
            FOREIGN KEY (TraineeId) REFERENCES dbo.Trainees(Id),
        CONSTRAINT FK_WESetLogs_Gyms
            FOREIGN KEY (GymId) REFERENCES dbo.Gyms(Id)
    );
    CREATE INDEX IX_WESetLogs_WE_Trainee     ON dbo.WorkoutExerciseSetLogs(WorkoutExerciseId, TraineeId);
    CREATE INDEX IX_WESetLogs_Trainee_Logged ON dbo.WorkoutExerciseSetLogs(TraineeId, LoggedAt DESC);
END
GO
