# Secrets — where they live

`appsettings.json` is checked into source control and **must never contain real
secrets** (API keys, JWT signing key, connection strings to production DBs).
All credentials are loaded at runtime from one of three sources, in this order:

| Environment | Source                                                     | How to set                                                                    |
|-------------|------------------------------------------------------------|-------------------------------------------------------------------------------|
| **Dev**     | `dotnet user-secrets` (per-user, outside the repo)         | `dotnet user-secrets set "Jwt:SecretKey" "<value>" --project src/FitX.Api`    |
| **Staging** | Environment variables (Docker / systemd / IIS app pool)    | `JWT__SECRETKEY=<value>` (note the `__` separator for nested keys)            |
| **Prod**    | Azure Key Vault / AWS Secrets Manager / 1Password / Vault  | Wire via the secret-manager's ASP.NET Core config provider                    |

The host always merges all three; later sources override earlier ones, so a
production env-var beats whatever happens to be in user-secrets on the box.

## Local first-time setup

After `git clone`, run these once on a dev machine:

```bash
dotnet user-secrets init    --project src/FitX.Api    # only if not already done

# Pick a JWT signing key (HS256 needs >= 32 random bytes; we use 64 here).
dotnet user-secrets set "Jwt:SecretKey" "$(openssl rand -base64 64 | tr -d '\n')" --project src/FitX.Api

# Optional — only needed if you want a real LLM. The Stub provider works without keys.
dotnet user-secrets set "Ai:OpenAI:ApiKey" "sk-..."     --project src/FitX.Api
dotnet user-secrets set "Ai:Gemini:ApiKey" "AI..."      --project src/FitX.Api

# Optional — only needed if you want real email delivery. The Log sender prints
# emails to the console (useful for testing password reset locally).
dotnet user-secrets set "Email:Resend:ApiKey" "re_..."  --project src/FitX.Api

# Sanity check
dotnet user-secrets list --project src/FitX.Api
```

User-secrets are stored under
`%APPDATA%\Microsoft\UserSecrets\<UserSecretsId>\secrets.json` on Windows or
`~/.microsoft/usersecrets/<UserSecretsId>/secrets.json` on macOS/Linux. The
ID for this project is in `src/FitX.Api/FitX.Api.csproj` under `<UserSecretsId>`.

## Production: environment variables

Mapping rule for ASP.NET Core: nested config keys use `__` (double underscore).

```
JWT__SECRETKEY                 → Jwt:SecretKey
AI__PROVIDER                   → Ai:Provider              (Stub|OpenAI|Gemini)
AI__OPENAI__APIKEY             → Ai:OpenAI:ApiKey
AI__OPENAI__MODEL              → Ai:OpenAI:Model
AI__GEMINI__APIKEY             → Ai:Gemini:ApiKey
AI__GEMINI__MODEL              → Ai:Gemini:Model
EMAIL__PROVIDER                → Email:Provider           (Log|Resend)
EMAIL__RESEND__APIKEY          → Email:Resend:ApiKey
EMAIL__FROMADDRESS             → Email:FromAddress
EMAIL__PUBLICBASEURL           → Email:PublicBaseUrl
CONNECTIONSTRINGS__DEFAULTCONNECTION → ConnectionStrings:DefaultConnection
```

## What happens when a secret is missing?

- **JWT secret missing or short** → `IssuerSigningKey` constructor throws on app
  startup. The app fails fast with a clear message; no half-broken state.
- **AI API key missing** for the configured provider → DI auto-downgrades to
  the `Stub` provider (`Infrastructure/DependencyInjection.cs > ResolveAiProvider`),
  so the app keeps running with canned AI responses.

## Rotation

To rotate the JWT signing key in production, set the new value in your secret
store and restart the API. All existing access tokens become invalid; refresh
tokens that haven't been rotated will fail at the next refresh, which is the
intended behavior for a key compromise.
