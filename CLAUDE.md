# Event Booking Platform

REST API for event booking: venues, organizers, categories, events, ticket types,
orders (15-minute reservation), tickets with check-in, reviews and sales reports.

Stack: .NET 10, ASP.NET Core Web API, EF Core 10 + PostgreSQL (Npgsql).

## Architecture (Clean Architecture)

- `Domain/` — entities and enums only. No external dependencies.
- `Application/` — DTOs, FluentValidation validators, service interfaces (`I*Service`) and services with business logic,
  abstractions (`Abstractions/`: repositories, `IUnitOfWork`, `ICacheService`, `ICurrentUser`, `ITokenService`, `IEmailService`).
  No EF Core here.
- `Infrastructure/` — `AppDbContext`, Fluent API configurations, migrations, repositories (SQL projections), caching,
  security (password hasher, JWT), email, seeding.
- `WebApi/` — controllers, exception handler, filters, auth setup, background services, `Program.cs`.
- `tests/` — `Application.UnitTests` (xUnit v3 + NSubstitute) and `WebApi.IntegrationTests` (WebApplicationFactory + real PostgreSQL).

## Working rules

- Never delete files, code or data without the owner's explicit "yes".
- Work in stages. Before each stage show the plan and the list of files, and wait for "ok".
- Commit to `main` after each completed stage, authored by the owner only — no `Co-Authored-By` or other AI attribution lines. Never push without an explicit command.
- New NuGet / npm packages only with the owner's consent.
- After each stage: `dotnet build` with no errors or warnings, `dotnet test` green,
  plus a short summary of what changed and what to check manually.
- No secrets in code, `appsettings.json` or logs. Use User Secrets (dev) and environment variables (prod).

## Commands

```bash
dotnet build
dotnet test                      # unit + integration (integration needs PostgreSQL, see README "Tests")
dotnet run --project WebApi
docker compose up --build        # whole stack: postgres, redis, api, frontend (nginx), mailpit
dotnet ef migrations add <Name> --project Infrastructure --startup-project WebApi
dotnet ef database update --project Infrastructure --startup-project WebApi
```

## Conventions

- Controllers in `WebApi/Controllers`, service interfaces named `I<Entity>Service`.
- Entities never leave the API — only DTOs.
- All dates are stored in UTC.
- Every endpoint requires authentication unless marked `[AllowAnonymous]`; roles via `[Authorize(Roles = Roles.X)]`;
  resource ownership is checked in the services through `ICurrentUser`.
- Business errors are thrown as `NotFound/Conflict/BadRequest/Unauthorized/ForbiddenException`; never return HTTP codes from Application.
