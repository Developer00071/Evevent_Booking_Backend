# Event Booking Platform

REST API for event booking: venues, organizers, categories, events, ticket types,
orders with a 15-minute reservation, tickets with check-in, reviews and sales reports.

**Stack:** .NET 10 · ASP.NET Core Web API · EF Core 10 · PostgreSQL

> The full README (architecture, DB schema, endpoints, Docker, security) is coming in later stages.

## Quick start (local)

Requirements: .NET 10 SDK, PostgreSQL 14+, `dotnet-ef` tool (`dotnet tool install -g dotnet-ef`).

```bash
# 1. Secrets (stored outside the repository, see "Configuration" below)
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Host=localhost;Port=5432;Database=EventBooking;Username=postgres;Password=<your-password>" --project WebApi
dotnet user-secrets set "Jwt:Key" "<random-string-at-least-32-characters>" --project WebApi

# 2. Database
dotnet ef database update --project Infrastructure --startup-project WebApi

# 3. Run
dotnet run --project WebApi
```

Swagger UI: `http://localhost:5147/swagger`

## Configuration

`WebApi/appsettings.json` is a template **without secrets** and is safe to commit.
All configuration keys with placeholder values are listed in
[`WebApi/appsettings.Example.json`](WebApi/appsettings.Example.json).

| Section | Keys | Secret? |
|---|---|---|
| `ConnectionStrings` | `DefaultConnection` | yes (contains the DB password) |
| `Jwt` | `Key` | yes |
| `Jwt` | `Issuer`, `Audience`, `AccessTokenMinutes`, `RefreshTokenDays` | no |
| `Smtp` | `Username`, `Password` | yes |
| `Smtp` | `Host`, `Port`, `UseSsl`, `From`, `FromName` | no |
| `Cors` | `AllowedOrigins` (array of frontend URLs) | no |

Settings are bound to strongly typed classes (`JwtOptions`, `SmtpOptions`, `CorsOptions`) and
validated on startup (`ValidateDataAnnotations().ValidateOnStart()`).
**The API refuses to start** if a required value is missing — for example an empty `Jwt:Key`
or a key shorter than 32 characters.

### Development — User Secrets

Secrets live in your user profile, never in the repository:

```bash
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Host=localhost;Port=5432;Database=EventBooking;Username=postgres;Password=<your-password>" --project WebApi
dotnet user-secrets set "Jwt:Key" "<random-string-at-least-32-characters>" --project WebApi
dotnet user-secrets set "Smtp:Username" "<smtp-username>" --project WebApi
dotnet user-secrets set "Smtp:Password" "<smtp-password>" --project WebApi
dotnet user-secrets list --project WebApi
```

Generate a strong JWT key in PowerShell:

```powershell
[Convert]::ToBase64String([Security.Cryptography.RandomNumberGenerator]::GetBytes(48))
```

Non-secret development values (local SMTP on port 1025, CORS for `http://localhost:5173`)
are in `WebApi/appsettings.Development.json`.

### Production / Docker — environment variables

Use `__` (double underscore) as the section separator; array items use an index:

```bash
ConnectionStrings__DefaultConnection="Host=db;Port=5432;Database=EventBooking;Username=postgres;Password=..."
Jwt__Key="..."
Smtp__Host="smtp.example.com"
Smtp__Username="..."
Smtp__Password="..."
Smtp__From="no-reply@example.com"
Cors__AllowedOrigins__0="https://app.example.com"
```
