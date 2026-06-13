-- =============================================================
-- AI-generated nutrition tables (run once against FitCoatch DB)
-- =============================================================

IF NOT EXISTS (SELECT 1 FROM sys.tables WHERE name = 'MealPlans')
BEGIN
    CREATE TABLE dbo.MealPlans
    (
        Id              BIGINT IDENTITY(1,1) NOT NULL,
        UserId          BIGINT NOT NULL,
        GymId           BIGINT NOT NULL,
        AssessmentId    BIGINT NULL,
        PlanName        NVARCHAR(200) NOT NULL,
        Goal            NVARCHAR(100) NOT NULL,        -- Lose Weight / Build Muscle / Maintain
        DailyCalories   INT NOT NULL,
        ProteinGrams    DECIMAL(6,2) NULL,
        CarbsGrams      DECIMAL(6,2) NULL,
        FatGrams        DECIMAL(6,2) NULL,
        WaterLiters     DECIMAL(4,2) NULL,
        Notes           NVARCHAR(MAX) NULL,
        IsAiGenerated   BIT NOT NULL CONSTRAINT DF_MealPlans_IsAi DEFAULT(1),
        IsActive        BIT NOT NULL CONSTRAINT DF_MealPlans_IsActive DEFAULT(1),
        StartDate       DATE NULL,
        EndDate         DATE NULL,
        CreatedAt       DATETIME NOT NULL CONSTRAINT DF_MealPlans_CreatedAt DEFAULT(GETDATE()),
        UpdatedAt       DATETIME NULL,
        CONSTRAINT PK_MealPlans PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_MealPlans_Users        FOREIGN KEY (UserId)        REFERENCES dbo.Users(Id),
        CONSTRAINT FK_MealPlans_Assessments  FOREIGN KEY (AssessmentId)  REFERENCES dbo.Assessments(Id)
    );
    CREATE INDEX IX_MealPlans_UserId   ON dbo.MealPlans(UserId);
    CREATE INDEX IX_MealPlans_GymId    ON dbo.MealPlans(GymId);
    CREATE INDEX IX_MealPlans_Active   ON dbo.MealPlans(UserId, IsActive);
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.tables WHERE name = 'Meals')
BEGIN
    CREATE TABLE dbo.Meals
    (
        Id              BIGINT IDENTITY(1,1) NOT NULL,
        MealPlanId      BIGINT NOT NULL,
        MealType        NVARCHAR(50) NOT NULL,           -- Breakfast / Lunch / Dinner / Snack
        MealName        NVARCHAR(200) NOT NULL,
        Description     NVARCHAR(MAX) NULL,
        Calories        INT NOT NULL,
        Protein         DECIMAL(6,2) NULL,
        Carbs           DECIMAL(6,2) NULL,
        Fat             DECIMAL(6,2) NULL,
        MealTime        TIME NULL,
        ImageUrl        NVARCHAR(1000) NULL,
        IsRecommended   BIT NOT NULL CONSTRAINT DF_Meals_IsRec DEFAULT(1),
        SortOrder       INT NOT NULL CONSTRAINT DF_Meals_Sort DEFAULT(1),
        CreatedAt       DATETIME NOT NULL CONSTRAINT DF_Meals_Created DEFAULT(GETDATE()),
        CONSTRAINT PK_Meals PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_Meals_MealPlans FOREIGN KEY (MealPlanId) REFERENCES dbo.MealPlans(Id)
    );
    CREATE INDEX IX_Meals_MealPlanId ON dbo.Meals(MealPlanId);
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.tables WHERE name = 'MealItems')
BEGIN
    CREATE TABLE dbo.MealItems
    (
        Id              BIGINT IDENTITY(1,1) NOT NULL,
        MealId          BIGINT NOT NULL,
        FoodName        NVARCHAR(200) NOT NULL,
        Quantity        DECIMAL(8,2) NOT NULL,
        Unit            NVARCHAR(50) NOT NULL,           -- gram / piece / cup
        Calories        INT NULL,
        Protein         DECIMAL(6,2) NULL,
        Carbs           DECIMAL(6,2) NULL,
        Fat             DECIMAL(6,2) NULL,
        CreatedAt       DATETIME NOT NULL CONSTRAINT DF_MealItems_Created DEFAULT(GETDATE()),
        CONSTRAINT PK_MealItems PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_MealItems_Meals FOREIGN KEY (MealId) REFERENCES dbo.Meals(Id)
    );
    CREATE INDEX IX_MealItems_MealId ON dbo.MealItems(MealId);
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.tables WHERE name = 'DailyNutritionTracking')
BEGIN
    CREATE TABLE dbo.DailyNutritionTracking
    (
        Id                 BIGINT IDENTITY(1,1) NOT NULL,
        UserId             BIGINT NOT NULL,
        MealPlanId         BIGINT NULL,
        TrackingDate       DATE NOT NULL,
        TotalCalories      INT NULL,
        TotalProtein       DECIMAL(6,2) NULL,
        TotalCarbs         DECIMAL(6,2) NULL,
        TotalFat           DECIMAL(6,2) NULL,
        WaterIntakeLiters  DECIMAL(4,2) NULL,
        Notes              NVARCHAR(MAX) NULL,
        CreatedAt          DATETIME NOT NULL CONSTRAINT DF_DailyNut_Created DEFAULT(GETDATE()),
        CONSTRAINT PK_DailyNutritionTracking PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_DailyNut_Users       FOREIGN KEY (UserId)     REFERENCES dbo.Users(Id),
        CONSTRAINT FK_DailyNut_MealPlans   FOREIGN KEY (MealPlanId) REFERENCES dbo.MealPlans(Id),
        CONSTRAINT UQ_DailyNut_User_Date   UNIQUE (UserId, TrackingDate)
    );
    CREATE INDEX IX_DailyNut_User_Date ON dbo.DailyNutritionTracking(UserId, TrackingDate DESC);
END
GO
