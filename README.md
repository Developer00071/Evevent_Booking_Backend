# ✈️ TripTix — Event Booking Platform

[![CI](https://github.com/Developer00071/Evevent_Booking_Backend/actions/workflows/ci.yml/badge.svg)](https://github.com/Developer00071/Evevent_Booking_Backend/actions/workflows/ci.yml)

*Tickets to your next adventure.* A full-stack event booking platform: venues, organizers, categories, events,
ticket types, orders with a 15-minute reservation, boarding-pass tickets with check-in, reviews and sales reports.

**Backend:** .NET 10 · ASP.NET Core Web API · EF Core 10 · PostgreSQL · JWT · Redis (HybridCache, queue, locks) · MailKit · FluentValidation · Serilog · Swagger

**Frontend:** React 19 (JavaScript) · Vite · React Router · Axios · react-hook-form · Tailwind CSS

> The full README (architecture, DB schema, endpoints, Docker, security) is coming in later stages.

## Quick start with Docker (one command)

Requirements: Docker Desktop.

```bash
cp .env.example .env        # then set POSTGRES_PASSWORD and JWT_KEY
docker compose up --build
```

| Service | URL |
|---|---|
| TripTix app | http://localhost:8080 |
| Swagger | http://localhost:8080/swagger |
| Health | http://localhost:8080/health |
| Mailpit (all emails) | http://localhost:8025 |

The stack: **postgres** (data volume) · **redis** (cache, email queue, locks) · **api** (ASP.NET Core) ·
**frontend** (nginx serving the React build and proxying `/api`, `/swagger`, `/health` to the API) · **mailpit** (SMTP catcher).
Migrations and demo data are applied automatically when the API starts; demo accounts use the password `Demo123!`.
Stop with `docker compose down` (add `-v` to delete the database volume).

### Local single-container variant (slow or restricted network)

If Docker Hub or the .NET SDK image cannot be downloaded, run TripTix with only four images
(`postgres`, `redis`, `mailpit`, `mcr.microsoft.com/dotnet/aspnet:10.0`). The React app and the API are built
on your computer and packed into one container — the API also serves the website:

```bash
scripts\docker-local.cmd
```

Same addresses: http://localhost:8080 (app and `/swagger`), http://localhost:8025 (Mailpit).
Stop with `docker compose -f docker-compose.local.yml down`. When the network allows, switch back to the main
variant (`docker compose -f docker-compose.local.yml down`, then `docker compose up --build`).

## Quick start (local)

Requirements: .NET 10 SDK, PostgreSQL 14+, `dotnet-ef` tool (`dotnet tool install -g dotnet-ef`).

```bash
# 1. Secrets (stored outside the repository, see "Configuration" below)
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Host=localhost;Port=5432;Database=EventBooking;Username=postgres;Password=<your-password>" --project WebApi
dotnet user-secrets set "Jwt:Key" "<random-string-at-least-32-characters>" --project WebApi

# 2. Run — in Development pending migrations and demo data are applied automatically
dotnet run --project WebApi
```

Frontend (requires Node.js 20+), in a second terminal:

```bash
cd frontend
npm install
npm run dev
```

Open `http://localhost:5173` — the Vite dev server proxies `/api` to the API on `http://localhost:5147`.

To apply migrations manually instead:

```bash
dotnet ef database update --project Infrastructure --startup-project WebApi
```

Swagger UI: `http://localhost:5147/swagger` · Health: `http://localhost:5147/health`

### Demo accounts (Development seed)

All demo accounts use the password **`Demo123!`** (created only when `Database:SeedDemoData` is `true`).

| Role | Email |
|---|---|
| Admin | `admin@eventbooking.local` |
| Organizer (Skyline Events) | `contact@skyline-events.example` |
| Organizer (TechWorld Conferences) | `hello@techworld.example` |
| Organizer (Art & Soul Collective) | `info@artsoul.example` |
| Attendee | `alice@example.com`, `bob@example.com`, `carol@example.com`, `dave@example.com`, `eve@example.com` |

In Swagger: call `POST /api/auth/login`, copy `data.accessToken`, press **Authorize** and paste it.

## Configuration

`WebApi/appsettings.json` is a template **without secrets** and is safe to commit.
All configuration keys with placeholder values are listed in
[`WebApi/appsettings.Example.json`](WebApi/appsettings.Example.json).

| Section | Keys | Secret? |
|---|---|---|
| `ConnectionStrings` | `DefaultConnection` | yes (contains the DB password) |
| `ConnectionStrings` | `Redis` (empty = in-memory cache only) | yes if it has a password |
| `Jwt` | `Key` | yes |
| `Jwt` | `Issuer`, `Audience`, `AccessTokenMinutes`, `RefreshTokenDays` | no |
| `Smtp` | `Username`, `Password` | yes |
| `Smtp` | `DeliveryMethod` (`Smtp` or `PickupDirectory`), `Host`, `Port`, `UseSsl`, `From`, `FromName`, `PickupDirectory`, `MaxAttempts` | no |
| `Cors` | `AllowedOrigins` (array of frontend URLs) | no |
| `Database` | `MigrateOnStartup`, `SeedDemoData` (`true` in Development) | no |
| `Seed` | `AdminEmail`, `AdminPassword` — creates the first admin in production | yes (password) |
| `Auth` | `FrontendBaseUrl` (links in emails), `RequireConfirmedEmail`, token lifetimes, lockout | no |
| `RateLimiting` | `AuthPermitLimit` (requests per minute per IP on auth endpoints, default 10) | no |
| `Swagger` | `Enabled` (always on in Development) | no |
| `Serilog` | log levels and sinks | no |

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

### Docker variables (`.env`)

| Variable | Required | Default | Purpose |
|---|---|---|---|
| `POSTGRES_PASSWORD` | yes | – | database password |
| `JWT_KEY` | yes | – | JWT signing key, 32+ characters |
| `POSTGRES_DB`, `POSTGRES_USER` | no | `eventbooking`, `postgres` | database name and user |
| `PUBLIC_URL` | no | `http://localhost:8080` | public address (email links, CORS) |
| `APP_PORT`, `MAILPIT_UI_PORT` | no | `8080`, `8025` | host ports |
| `SEED_DEMO_DATA` | no | `true` | demo events and accounts |
| `ADMIN_EMAIL`, `ADMIN_PASSWORD` | no | – | creates the first admin |
| `MAIL_FROM`, `SWAGGER_ENABLED` | no | `no-reply@triptix.local`, `true` | sender address, Swagger UI |

In Docker the API is not published on a host port: it is reachable only through nginx, so `X-Forwarded-For`
is trusted (`ReverseProxy:Enabled`) and rate limiting sees the real client IP. TLS should be terminated in front of
nginx in a real deployment (the refresh cookie is `Secure`; browsers allow it on `http://localhost` only).

### Production / Docker — environment variables

Use `__` (double underscore) as the section separator; array items use an index:

```bash
ConnectionStrings__DefaultConnection="Host=db;Port=5432;Database=EventBooking;Username=postgres;Password=..."
Jwt__Key="..."
Smtp__Host="smtp.example.com"
Smtp__Username="..."
Smtp__Password="..."
Smtp__From="no-reply@example.com"
ConnectionStrings__Redis="redis:6379"
Cors__AllowedOrigins__0="https://app.example.com"
Auth__FrontendBaseUrl="https://app.example.com"
Seed__AdminEmail="admin@example.com"
Seed__AdminPassword="..."   # used once to create the first admin
```

## Architecture

Clean Architecture — dependencies point inwards:

```
WebApi ──► Application ──► Domain
   │            ▲
   └──► Infrastructure
```

| Layer | Contents | Depends on |
|---|---|---|
| `Domain` | Entities, enums | nothing |
| `Application` | Services (business rules), DTOs, FluentValidation validators, exceptions, abstractions (`I*Repository`, `IUnitOfWork`, `ICacheService`) | Domain, FluentValidation |
| `Infrastructure` | EF Core `AppDbContext`, configurations, migrations, repositories with SQL projections, HybridCache + Redis, health checks, seeding | Application, Domain |
| `WebApi` | Controllers, global exception handler, validation filter, Swagger, Serilog, background services | all |

### API conventions

- Routes start with `/api/...`; `GET /health` reports PostgreSQL and Redis status.
- Successful responses: `{ "success": true, "data": ..., "message": "..." }`.
- Errors: RFC 9457 ProblemDetails with `traceId` — `400` validation (with `errors` per field), `404` not found,
  `409` business conflict / concurrent update, `500` unexpected (logged, no stack trace in the response).
- Enums are serialized as strings (`"Published"`, `"Paid"`).
- Every I/O method is `async` and receives the request `CancellationToken`.

### Caching

`HybridCache` (memory L1 + Redis L2 when `ConnectionStrings:Redis` is set) caches the event catalog (2 min),
event details (1 min) and categories (1 h). Entries are invalidated by tags: changing an event clears its details
and the catalog; creating, cancelling or expiring an order clears the details of that event (ticket availability).
Without Redis the API works with the in-memory cache only.

## Frontend

`frontend/` — React (JavaScript) single-page app built with Vite and Tailwind CSS.

| Feature | Implementation |
|---|---|
| API client | Axios instance (`src/api/client.js`), base URL from `VITE_API_BASE_URL`; adds the access token to every request; on `401` refreshes the session once (concurrent requests share one refresh) and retries |
| Session | Access token kept **in memory only**; the refresh token is an HttpOnly cookie, so the session is restored on page reload without storing tokens in `localStorage` |
| Auth & roles | `AuthContext`, `RequireAuth` route guard with roles, navigation and buttons shown by role (attendee / organizer / admin) |
| Pages | Sign in / sign up (attendee or organizer), email confirmation, forgot / reset password; event catalog with search, filters, sorting and pagination (state in the URL); event details with ticket purchase and reviews; create / edit event, ticket types, publish / cancel / delete, sales report; my orders (15-minute countdown, pay, cancel) and my tickets; organizer dashboard with check-in by ticket code; admin (top events, venues, attendees, organizers); profile and password change |
| Forms | react-hook-form with client rules mirroring the API; server ProblemDetails errors shown next to the fields |
| Design | Travel theme: events as destination postcards (city codes, "departs" stamps), tickets as boarding passes with a real QR code, itinerary-style orders |
| QR tickets | Every ticket has a QR code (`GET /api/tickets/{code}/qr`, PNG via QRCoder, error-correction level Q); tap it to open full screen at the gate. Organizers check guests in with the **camera scanner** (qr-scanner: native `BarcodeDetector` where available, WebWorker fallback) or by typing the code |
| Effects | Animated aurora hero with a paper plane flying along a dashed route, sunset gradient text, glass header, 3D tilt cards with cursor glare, reveal-on-scroll, count-up stats, destination marquee, shimmer skeletons, confetti after payment, page transitions — pure CSS/React, no animation libraries; all motion is disabled for `prefers-reduced-motion` |
| UX | Loading and empty states everywhere, responsive layout with a mobile menu, one consistent design system |
| Security | User content is rendered as text (React escaping, no `dangerouslySetInnerHTML`) |

Environment (`frontend/.env.example`):

| Variable | Default | Purpose |
|---|---|---|
| `VITE_API_BASE_URL` | `/api` | API base URL used by the browser |
| `VITE_API_PROXY_TARGET` | `http://localhost:5147` | where the dev server forwards `/api` |

## Tests

```bash
dotnet test
```

| Project | What is tested | Tools |
|---|---|---|
| `tests/Application.UnitTests` | Business rules of the services with mocked repositories: ticket reservation and limits, payment window, order cancellation and expiration, login / lockout / refresh-token rotation and reuse detection, registration and password reset, event ownership and publishing, check-in window; validators (password policy, event dates, paging) | xUnit v3, NSubstitute, fake clock (`TimeProvider`) |
| `tests/WebApi.IntegrationTests` | The real API in memory (`WebApplicationFactory`) against a real PostgreSQL: register → confirm email → login → protected endpoint, 401/403 by role, resource ownership, refresh-cookie rotation, validation and ProblemDetails, health check, security headers | xUnit v3, `Microsoft.AspNetCore.Mvc.Testing` |

Integration tests create a **separate database** `eventbooking_tests_<guid>` for every run (migrations + demo seed)
and drop it afterwards — your development database is never touched. The PostgreSQL server is taken from:

1. the `EVENTBOOKING_TEST_DB` environment variable, e.g. `Host=localhost;Port=5432;Username=postgres;Password=...`, or
2. the WebApi User Secrets (`ConnectionStrings:DefaultConnection`) — so locally it works with no extra setup.

If no server is configured or reachable, the integration tests are **skipped** with the reason, unit tests still run.

## Continuous integration

GitHub Actions (`.github/workflows/ci.yml`) runs on every push to `main` and on pull requests:

| Job | What it checks |
|---|---|
| **Backend** | `dotnet build -warnaserror` (Release), no pending EF Core model changes, all unit and integration tests against a PostgreSQL service container |
| **Frontend** | `npm ci` + production build |
| **Docker** | builds the images, starts the whole `docker compose` stack and checks: `/health` reports PostgreSQL **and Redis** healthy, the SPA is served by nginx, the catalog API answers, a demo user can sign in, and a password-reset email travels through the Redis queue to Mailpit |

## Email

Transactional emails with responsive HTML templates (`Infrastructure/Email/Templates`, every value HTML-encoded)
and a plain-text alternative:

| Email | When |
|---|---|
| Confirm your email | after registration / "resend confirmation" |
| Reset your password | "forgot password" |
| Your tickets (order #N) | after an order is paid: ticket types, codes, total and a **QR code per ticket** embedded in the email (`cid:` inline images, visible without loading external content) |
| Event cancelled | to every buyer when the organizer cancels an event (with refund amount) |

**Delivery never blocks or breaks a request.** The service renders the email and puts it into a queue;
the `EmailDispatcher` background worker sends it with MailKit, retries with exponential backoff
(`Smtp:MaxAttempts`) and logs failures. With Redis configured the queue is a durable Redis list
(reliable-queue pattern: survives restarts, shared by all instances, failed emails go to `eventbooking:emails:dead`);
without Redis an in-memory channel is used.

### Checking emails during development

**Default (no setup):** in Development `Smtp:DeliveryMethod` is `PickupDirectory` — every email is saved as an
`.eml` file into the `.emails/` folder in the repository root (git-ignored). Open it with Outlook / Thunderbird or
drag it into the browser.

**Mailpit (local SMTP with a web inbox):** download the single binary from
[mailpit releases](https://github.com/axllent/mailpit/releases) (or `docker run -p 1025:1025 -p 8025:8025 axllent/mailpit`), run it and switch to SMTP:

```bash
dotnet user-secrets set "Smtp:DeliveryMethod" "Smtp" --project WebApi
# Host/Port are already localhost:1025 in appsettings.Development.json; inbox: http://localhost:8025
```

**Mailtrap (sandbox inbox in the cloud):** create a free inbox at mailtrap.io → *SMTP settings*:

```bash
dotnet user-secrets set "Smtp:DeliveryMethod" "Smtp" --project WebApi
dotnet user-secrets set "Smtp:Host" "sandbox.smtp.mailtrap.io" --project WebApi
dotnet user-secrets set "Smtp:Port" "587" --project WebApi
dotnet user-secrets set "Smtp:UseSsl" "true" --project WebApi
dotnet user-secrets set "Smtp:Username" "<mailtrap-username>" --project WebApi
dotnet user-secrets set "Smtp:Password" "<mailtrap-password>" --project WebApi
```

**Gmail (real delivery):** enable 2-Step Verification, create an *App password* (Google Account → Security →
App passwords) and use it instead of your normal password:

```bash
dotnet user-secrets set "Smtp:DeliveryMethod" "Smtp" --project WebApi
dotnet user-secrets set "Smtp:Host" "smtp.gmail.com" --project WebApi
dotnet user-secrets set "Smtp:Port" "587" --project WebApi
dotnet user-secrets set "Smtp:UseSsl" "true" --project WebApi
dotnet user-secrets set "Smtp:Username" "you@gmail.com" --project WebApi
dotnet user-secrets set "Smtp:Password" "<16-character-app-password>" --project WebApi
dotnet user-secrets set "Smtp:From" "you@gmail.com" --project WebApi
```

## Background jobs

| Job | What it does | Multiple instances |
|---|---|---|
| `EmailDispatcher` | Sends queued emails with retries | Redis queue is shared; each email is taken by one instance |
| `OrderExpirationService` | Every minute expires unpaid orders older than 15 minutes and releases their tickets | Redis lock (`SET NX` with expiry) — runs on one instance at a time |

## Security

| Area | Implementation |
|---|---|
| Authentication | JWT access token (15 min, HMAC-SHA256, issuer/audience/lifetime validated) in `Authorization: Bearer` |
| Refresh tokens | Random 384-bit token in an **HttpOnly, Secure, SameSite=Strict** cookie limited to `/api/auth`; only the SHA-256 hash is stored; **rotated** on every refresh; reuse of a revoked token revokes all sessions of the user; revoked on logout, password change and reset |
| Passwords | ASP.NET Core Identity `PasswordHasher` (PBKDF2-HMAC-SHA512, salted); policy: 8+ chars, upper, lower, digit, symbol; lockout for 15 min after 5 wrong attempts; same error for unknown email and wrong password |
| Email confirmation / password reset | One-time tokens (hash stored), 24 h / 60 min lifetime, single use, a new link invalidates the previous one; "forgot password" never reveals whether an email exists |
| Authorization | Secure by default (fallback policy requires a signed-in user, public endpoints are `[AllowAnonymous]`); roles **Admin / Organizer / Attendee** via `[Authorize(Roles = ...)]` |
| Resource ownership | Attendees see and change only their own orders, tickets and profile; organizers manage only events of their own company (and see their drafts, sales and check-ins); admins can access everything; drafts are hidden from the public |
| Rate limiting | Login, registration, confirmation and password endpoints: 10 requests/min per IP, `429` with `Retry-After` |
| Transport & headers | HTTPS redirection + HSTS outside Development; CORS only for configured frontend origins; `X-Content-Type-Options`, `X-Frame-Options: DENY`, `Referrer-Policy`, `Permissions-Policy` |
| Input | Only DTOs are bound (no mass assignment), FluentValidation on every input, EF Core parameterized queries (LIKE patterns escaped) |
| Secrets & logs | No secrets in the repository (User Secrets / environment variables); passwords, tokens and email contents are never logged |

### Roles and endpoints

| Endpoint group | Anonymous | Attendee | Organizer | Admin |
|---|---|---|---|---|
| Catalog, event details, reviews, categories, venues, organizers | read | read | read (+ own drafts) | read |
| Create/edit/publish/cancel/delete events, ticket types | – | – | own events | all |
| Orders: create, pay | – | own | – | – |
| Orders, tickets, profile: read / cancel | – | own | tickets of own events | all |
| Check-in, sales report | – | – | own events | all |
| Venues create/delete, attendees list, top-events report | – | – | – | ✔ |

## Database

PostgreSQL via EF Core (Fluent API configurations in `Infrastructure/Configurations`).

- **Constraints in the database, not only in code:** unique emails, unique ticket code, one review per attendee
  per event, unique ticket type name per event, check constraints for prices, capacity, rating (1–5),
  `SoldCount <= Quantity` and `EndDate > StartDate`.
- **Delete behavior:** ticket types, tickets and reviews belong to their parent (cascade); venues, organizers,
  attendees and ticket types with sales are protected (restrict). Events use soft delete with matching
  global query filters and cannot be deleted while they have active orders.
- **Concurrency:** ticket purchases run in a SERIALIZABLE transaction with automatic retries
  (EF Core execution strategy); orders, ticket types and tickets have an optimistic concurrency token
  (PostgreSQL `xmin`), so "pay" and "expire" cannot overwrite each other.
- **Dates:** all `DateTime` values are stored as UTC (`timestamp with time zone`).
- **Lists are paginated:** `?page=1&pageSize=20` (max 100). Response shape:

```json
{ "items": [], "page": 1, "pageSize": 20, "totalCount": 0, "totalPages": 0, "hasPreviousPage": false, "hasNextPage": false }
```

### Demo data

When `Database:SeedDemoData` is `true` and the database is empty, the API seeds the demo accounts above, 4 venues, 3 organizers,
8 events (published, draft, cancelled and one past event with check-ins and reviews), 5 attendees
(`alice@example.com`, `bob@example.com`, `carol@example.com`, `dave@example.com`, `eve@example.com`)
and 6 paid orders. Event dates are relative to the current date, so upcoming events are always in the future.
