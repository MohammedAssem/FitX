# FitX — Performance Protocol

Blazor WebAssembly **(hosted by the ASP.NET Core API)** + .NET 8 gym management ecosystem.
Multi-gym, multi-role (SuperAdmin / Admin / Coach / Trainee) with JWT auth.

## One-click start

**Visual Studio:** set `FitX.Api` as the single startup project (Solution → Properties → Common Properties → Startup Project → Single startup project → `FitX.Api` → OK), then press **F5**.

**CLI:**
```powershell
.\run.ps1
```

That's it. The API listens on `https://localhost:7100` and serves both:

- `https://localhost:7100/`        → Blazor UI
- `https://localhost:7100/api/...` → REST endpoints
- `https://localhost:7100/swagger` → API docs

No CORS, no port mismatch, no second terminal.

## Solution layout (Clean Architecture)

```
FitX/
├── FitX.sln
├── run.ps1                  one-command launcher (builds + runs FitX.Api)
├── sql/
│   └── 01_RefreshTokens.sql Run once against FitCoatch to enable JWT refresh
└── src/
    ├── FitX.Domain          POCO entities (scaffolded from FitCoatch DB) + role enum
    ├── FitX.Application     DTOs, service interfaces, application services
    ├── FitX.Infrastructure  EF Core scaffolded DbContext, JWT, BCrypt auth
    ├── FitX.Api             ⭐ STARTUP — ASP.NET Core API + hosts Blazor WASM
    └── FitX.Client          Blazor WebAssembly (compiled to wasm by the SDK,
                               served as static files by FitX.Api)
```

`FitX.Api` references `FitX.Client`, so building Api builds and bundles the Blazor app.

## Database (Database First)

The schema lives in your `FitCoatch` SQL Server database (restored from the BAK). Code is scaffolded from it — no `dotnet ef migrations` needed.

### Setup steps

1. **Restore the BAK** to your SQL Server:
   ```sql
   RESTORE DATABASE [FitCoatch]
   FROM DISK = N'E:\FitCoatch'
   WITH MOVE 'FitCoatch'     TO 'C:\<sql-data-path>\FitCoatch.mdf',
        MOVE 'FitCoatch_log' TO 'C:\<sql-data-path>\FitCoatch_log.ldf',
        REPLACE, RECOVERY;
   ```

2. **Update connection string** in [src/FitX.Api/appsettings.json](src/FitX.Api/appsettings.json) if your server is not `.` (default):
   ```json
   "DefaultConnection": "Data Source=.;Initial Catalog=FitCoatch;Integrated Security=True;Trust Server Certificate=True"
   ```

3. **Run [sql/01_RefreshTokens.sql](sql/01_RefreshTokens.sql) once** against `FitCoatch` to add the JWT refresh-token table.

4. **Re-scaffold** if the schema changes (in PMC, Default project = `FitX.Infrastructure`):
   ```powershell
   Scaffold-DbContext "Data Source=.;Initial Catalog=FitCoatch;Integrated Security=True;Trust Server Certificate=True" `
       Microsoft.EntityFrameworkCore.SqlServer `
       -OutputDir Persistence/Scaffolded -Context FitCoatchDbContext `
       -Force -NoOnConfiguring -UseDatabaseNames
   ```
   Then move the new entities to `FitX.Domain/Entities/` and update the namespaces (existing files in `Persistence/Scaffolded/` are normally empty after the move).

## Authentication

- Passwords hashed with **BCrypt.Net-Next** (`$2a$11$…`).
- Login accepts either email **or** phone (`emailOrPhone` field).
- Roles stored as `int` in `dbo.Users.Role` and mapped in [FitX.Domain/Enums/UserRole.cs](src/FitX.Domain/Enums/UserRole.cs):

| Int | Role        |
|-----|-------------|
| 1   | SuperAdmin  |
| 2   | Admin       |
| 3   | Coach       |
| 4   | Trainee     |

- JWT settings in [appsettings.json](src/FitX.Api/appsettings.json) → `Jwt`. Replace `SecretKey` with a real 64+ char random string before deploying.

## API surface

| Method | Route                          | Auth                  |
|--------|--------------------------------|-----------------------|
| POST   | /api/auth/login                | anon                  |
| POST   | /api/auth/register             | anon                  |
| POST   | /api/auth/refresh-token        | anon                  |
| POST   | /api/auth/logout               | bearer                |
| GET    | /api/gyms/lookup?q=...         | anon (for register)   |
| GET    | /api/gyms                      | SuperAdmin            |
| POST   | /api/gyms                      | SuperAdmin            |
| GET    | /api/workouts                  | any                   |
| GET    | /api/workouts/{id}             | any                   |
| POST   | /api/workouts                  | Coach/Admin/SuperAdmin|
| PUT    | /api/workouts/{id}             | Coach/Admin/SuperAdmin|
| DELETE | /api/workouts/{id}             | Coach/Admin/SuperAdmin|
| POST   | /api/workouts/log              | Trainee               |
| GET    | /api/exercises                 | any                   |
| POST   | /api/exercises                 | Coach/Admin/SuperAdmin|
| GET    | /api/progress/{traineeId}      | any                   |
| POST   | /api/progress                  | any                   |
| GET    | /api/diet/trainee/{traineeId}  | any                   |
| POST   | /api/diet                      | Coach/Admin/SuperAdmin|
| GET    | /api/subscriptions             | any                   |
| POST   | /api/subscriptions             | Admin/SuperAdmin      |
| POST   | /api/subscriptions/payments    | Admin/SuperAdmin      |
| GET    | /api/attendance/today          | any                   |
| POST   | /api/attendance/check-in       | any                   |
| POST   | /api/attendance/check-out      | any                   |

## First run — register a user

Open `https://localhost:7100/`, click **Sign Up**, type 4+ characters in the **Gym** search field, pick a gym from the list, fill the rest, submit. The API hashes the password with BCrypt and creates the user.

Or in Swagger: `POST /api/auth/register`.
