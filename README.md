# Shefaa – Backend

> **Run everything on your machine:** `docker compose up -d --build`, then open http://localhost:8080. Full guide (Arabic): [docs/RUN-LOCAL.md](docs/RUN-LOCAL.md).

ASP.NET Core Web API on .NET 10 with EF Core and PostgreSQL. It covers BE1 (platform: accounts, profiles, verification, admin, trust, OTP, impact), BE2 (medicine and equipment donations) and BE3 (care and notifications), plus tests, CI and this README.

## Requirements

- .NET 10 SDK (`dotnet --version` should start with `10.`)
- Visual Studio 2022 (17.14+) or Visual Studio 2026, with the ASP.NET and web development workload
- PostgreSQL 15+ (`docker compose up -d db` starts one), or the whole stack with `docker compose up -d --build`

## Solution layout

| Project | Role |
|---|---|
| `Shefaa.Core` | Entities, enums, role names, repository and unit-of-work interfaces. No EF or web references. |
| `Shefaa.Data` | `ShefaaDbContext` (PostgreSQL), generic repository, unit of work, identity seeding. |
| `Shefaa.Services` | Business logic: accounts, profiles, verification, admin, audit, ratings, reports, trust score (BE1); catalog, listings, requests, chat, needs (BE2); consultations, notifications, blood, jobs, triage, heatmap (BE3). |
| `Shefaa.API` | Controllers, validation (FluentValidation), global error handling (ProblemDetails), Swagger, JWT. |
| `Shefaa.Tests` | xUnit unit tests (`Unit/`) and service + repository tests on SQLite in memory (`Integration/`). |

Layers depend downward only: API → Services → Core, and API → Data → Core.

## Setup (once)

From the repo root in PowerShell:

```powershell
.\scripts\setup.ps1
```

The script creates `Shefaa.sln`, adds the projects, installs NuGet packages and project references, and builds. Running it again is safe.

## Team workflow

The repo is private on a free GitHub plan, so branch protection is not available. The team follows these rules instead:

1. Never push directly to `main` or `develop`.
2. For each task, create a branch from `develop`: `feature/BE1-06-auth` (use the task ID).
3. Open a pull request into `develop`. Fill in the PR template.
4. One other member reviews and approves the PR.
5. Merge only when the CI check `build-and-test` is green.
6. `main` only gets merges from `develop` when a release is ready.

The solution file is `Shefaa.slnx` (created by .NET 10). Use it in every `dotnet` command.

## Manual steps (developer)

1. **Secrets.** Set the JWT key and, optionally, an admin account. Run these in the `Shefaa.API` folder:
   ```powershell
   dotnet user-secrets init --project src/Shefaa.API
   dotnet user-secrets set "Jwt:Key" "<at least 32 random characters>" --project src/Shefaa.API
   dotnet user-secrets set "Seed:AdminEmail" "admin@shefaa.local" --project src/Shefaa.API
   dotnet user-secrets set "Seed:AdminPassword" "<strong password>" --project src/Shefaa.API
   ```
2. **Initial migration.** Create it once, then commit the `Migrations` folder:
   ```powershell
   dotnet ef migrations add InitialCreate --project src/Shefaa.Data --startup-project src/Shefaa.API
   ```
   The API applies pending migrations on startup (`Database.MigrateAsync`).
3. **Run.** Start `Shefaa.API` from Visual Studio (https profile). Swagger opens at `/swagger`. Sign in with `POST /api/auth/login`, press **Authorize** and paste the `accessToken`.
4. **Tests.** `dotnet test` or Test Explorer.
5. **GitHub (BE1-01).** Create the repo, `develop` and `main` branches, and protect both (pull request required, one reviewer, CI must pass). Commit the `.github` folder.
6. **Azure (BE1-17).** Create an App Service and an Azure SQL database. Put the publish profile into the repo secret `AZURE_WEBAPP_PUBLISH_PROFILE` and the app name into `AZURE_WEBAPP_NAME`. Set `ConnectionStrings:Default`, `Jwt:*`, `Cors:AllowedOrigins` and `App:BaseUrl` as App Service settings. Do not put secrets in `appsettings.json`.
7. **Email (BE3-07).** Without a key, `LoggingEmailSender` only writes to the log. For real email set `SendGrid:ApiKey` and `SendGrid:FromEmail` (user secrets or App Service settings).
8. **AI triage (BE3-09, optional).** Set `Triage:ApiKey` (Anthropic) to use Claude. Without it, the triage endpoint runs on keyword rules.
9. **SMS (BE1-14).** Without settings, SMS (OTP codes, urgent alerts) is written to the log. For real SMS set `Twilio:AccountSid`, `Twilio:AuthToken` and `Twilio:FromNumber`.
10. **Background jobs (BE3-08).** Hangfire uses the same PostgreSQL database (schema `hangfire`, created on first start). The dashboard is at `/hangfire` in Development, local requests only.

## Endpoints (BE1)

| Method | Route | Who | Purpose |
|---|---|---|---|
| POST | `/api/auth/register` | anonymous | Create account, send confirmation email |
| POST | `/api/auth/confirm-email` | anonymous | Confirm email |
| POST | `/api/auth/login` | anonymous | Get access and refresh tokens |
| POST | `/api/auth/refresh` | anonymous | Rotate tokens |
| POST | `/api/auth/forgot-password` | anonymous | Send reset email (always 202) |
| POST | `/api/auth/reset-password` | anonymous | Set new password |
| GET / PUT | `/api/profile/health` | user | Health profile (private by default) |
| POST | `/api/profile/doctor` | user | Create doctor profile (unverified) |
| POST | `/api/profile/partner` | user | Create partner profile (unverified) |
| GET / POST | `/api/dependents` | user | List and add dependents |
| PUT / DELETE | `/api/dependents/{id}` | user | Edit and remove own dependents |
| POST | `/api/verification` | user | Submit a verification document |
| POST | `/api/reviews` | user | Rate another user (1–5) |
| POST | `/api/reports` | user | Report a user or content |
| POST | `/api/otp/send` | user | Send a 6-digit code to a phone number (rate limited) |
| POST | `/api/otp/verify` | user | Confirm the phone number with the code |
| GET | `/api/impact` | anonymous | Landing page counters: donors, verified doctors, verified partners |
| GET | `/api/admin/users?search=` | Admin | Search users |
| PUT | `/api/admin/users/{id}/status` | Admin | Active, Warned, Suspended or Blocked |
| GET | `/api/admin/verifications/pending` | Admin | Verification queue |
| POST | `/api/admin/verifications/{id}/decision` | Admin | Approve or reject (reason required) |
| GET | `/api/admin/reports/open` | Admin | Open reports |
| POST | `/api/admin/reports/{id}/decision` | Admin | Uphold or dismiss |
| GET | `/api/admin/audit-logs?take=` | Admin | Recent audit entries |

Enums are sent as strings (for example `"Clinic"`, `"Suspended"`).

## Care and notifications (BE3)

Consultations, doctor queue and sessions, notifications (in-app, email, SMS), blood donation, background jobs, AI triage and the shortage heatmap. Endpoints and rules are in `docs/BE3-*.md`; the frontend guide (hubs, flows, dates) is `docs/BE3-Frontend-Guide.md`.

## Security notes

- **Passwords:** ASP.NET Identity hashing, minimum 8 characters, uppercase letter and digit, lockout after 5 failed attempts for 15 minutes (NFR-004).
- **Tokens:** access tokens are short-lived JWTs (15 min). Refresh tokens are random, stored only as SHA-256 hashes with an expiry, and rotated on every use. Password reset revokes the refresh token.
- **CSRF:** not applicable. The API uses bearer tokens in the `Authorization` header, not cookies. (BE1-08 lists CSRF; this is the reason we do not add antiforgery tokens.)
- **XSS:** input is stripped of HTML tags on write (`InputSanitizer`), and React escapes on output.
- **SQL injection:** EF Core parameterises all queries. No raw SQL is used.
- **Dates:** every `DateTime` is stored and returned in UTC (JSON ends with `Z`); the frontend converts to local time.
- **Errors:** unknown exceptions return a generic 500 ProblemDetails. The details go to the log only.
- **Authorization:** admin endpoints require the `Admin` role. Dependents are checked for ownership, and a non-owned id returns 404, not 403.

## Decisions and deviations (please review)

- **Spatial storage.** The team plan says NetTopologySuite geography types (BE1-03). BE1 stores coordinates as `Lat`/`Lng` doubles with range checks, because the ERD prototype does this and BE2 owns location search (BE2-05). Switch in BE2 if the team prefers geography.
- **Catalog and banned list.** BE1-11 mentions admin APIs for the catalog and banned list. Those entities (Medicine, Category, ActiveIngredient, BannedSubstance) belong to BE2-01 and are not in this repo yet.
- **Allergies and listing context on reviews** depend on BE2 entities and are added when those land. Consultation context on reviews (`Review.ConsultationId`) was added in BE3-03.
- **Verification approval** verifies every profile the user has (doctor and/or partner). Splitting this needs a target type on `VerificationDocument`.
- **One general rating per reviewer and reviewee** (`/api/reviews`). Ratings given through a consultation (BE3-03) are separate: one per consultation. Both count in the trust score.
- **Trust score:** no ratings starts at 50, each rating maps 1–5 to 0–100, each upheld report subtracts 10 (`TrustScoreCalculator`). The team plan marks this as Should, but it is implemented.
- **Phone OTP (BE1-14)** uses Twilio when configured, otherwise the code is written to the log. **Impact statistics (BE1-15)** count accounts by role.
- **Swagger:** XML comments are included, and the **Authorize** button takes the JWT access token.
- **Rate limit on sign-in:** 5 attempts per IP every 15 minutes (login, forgot and reset password, OTP send and verify). A whole team testing from one network shares that limit; restart the API to reset it during a demo.

## Migration notes

The migration-free prototype (`shefaa_schema.sql`, SQLite) is for reference only. The real schema comes from EF migrations.
