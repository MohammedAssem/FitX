# FitX
Split FitX into two Blazor WASM apps: Client (Trainee/Coach) and Admin (Admin/SuperAdmin). Both use the same FitX.Api without changes. JWT and role-based auth stay the same. Shared code moves to a Razor Class Library. Deploy on app.fitx.com and admin.fitx.com.
