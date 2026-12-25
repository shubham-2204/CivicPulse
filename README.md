# CivicPulse

CivicPulse is a full-stack civic grievance reporting and resolution platform. Citizens report local municipal issues with location pins and photo evidence, track public reference numbers, browse a community map and nearby feed, and confirm or reopen resolved reports. Municipal officers manage assigned workloads and post field progress and resolution evidence, while administrators assign complaints, manage officers, review SLA compliance, and export records. The interface supports English and Hindi (`en` / `hi`) as well as light, dark, and system colour themes.

## Architecture

CivicPulse consists of an Angular single-page application, an ASP.NET Core HTTP API on .NET 10, and a MySQL 8.4 database.

| Layer / Folder | Responsibility |
| :--- | :--- |
| `backend/src/CivicPulse.Domain` | Entities, value rules, enums, domain exceptions, and complaint lifecycle state transitions. Zero external package or framework dependencies. |
| `backend/src/CivicPulse.Application` | Use cases, access policies, input validation, and persistence/security ports. Depends only on `Domain` and Entity Framework Core abstractions. |
| `backend/src/CivicPulse.Infrastructure` | EF Core MySQL persistence and migrations, MySQL error classification, session signing, BCrypt password hashing, reporter fingerprinting, SkiaSharp image processing, Photon geocoding, locality gazetteer lookup, start-up migration, administrator bootstrap, and demo seeding. |
| `backend/src/CivicPulse.Api` | HTTP controllers under `/api/v1`, cookie session authentication (`cp_session`), CSRF protection (`X-XSRF-TOKEN`), RFC 9457 problem-details error responses, security headers, options validation, and integrated SPA hosting. |
| `backend/tests` | `CivicPulse.UnitTests` (domain, application, and architecture rules) and `CivicPulse.IntegrationTests` (end-to-end API, persistence, security, and golden contract tests against `civicpulse_test`). |
| `frontend` | Zoneless Angular 22 application using standalone components, signals, Transloco (`en` / `hi`), Leaflet maps, Vitest unit tests, and Playwright end-to-end suites. |
| `contracts` | Shared golden JSON snapshots verified by both backend integration tests and frontend contract specs (see [contracts/README.md](contracts/README.md)). |
| `docs/gazetteer` | Data sources and provenance for the bundled Jaipur locality gazetteer (see [docs/gazetteer/jaipur-gazetteer-sources.md](docs/gazetteer/jaipur-gazetteer-sources.md)). |
| `scripts` | PowerShell build, test, and database-setup scripts plus offline gazetteer build scripts. |

## Prerequisites

- **.NET 10 SDK** (pinned by `global.json`)
- **Node.js 22 LTS** and **npm**
- **MySQL 8.4 LTS** server and command-line client bound to `127.0.0.1` (`3306`) with `max_allowed_packet >= 64M`
- Trusted ASP.NET Core HTTPS development certificate:

  ```powershell
  dotnet dev-certs https --trust
  ```

Create three UTF-8 (`utf8mb4`) schemas in MySQL:

- `civicpulse` — local development database
- `civicpulse_test` — integration test database (reset automatically between tests)
- `civicpulse_e2e` — end-to-end browser test database

Database access uses two MySQL accounts:

- `civicpulse_app@localhost` — DML-only runtime account (`SELECT`, `INSERT`, `UPDATE`, `DELETE`)
- `civicpulse_migrator@localhost` — schema-scoped migration account (DDL + DML on the three CivicPulse schemas)

Run `.\scripts\setup-db-accounts.ps1` once in PowerShell to provision `civicpulse_migrator@localhost`, store migration connection strings in local user-secrets, and narrow `civicpulse_app@localhost` to DML-only privileges.

## Secrets

Application secrets are never stored in the repository. During local development they are read from .NET user-secrets on `backend/src/CivicPulse.Api` (and `backend/tests/CivicPulse.IntegrationTests` for integration tests), or from `CIVICPULSE_`-prefixed environment variables.

| Setting | Project | Purpose |
| :--- | :--- | :--- |
| `ConnectionStrings:Default` | `CivicPulse.Api` | DML-only MySQL connection for schema `civicpulse` |
| `ConnectionStrings:Migration` | `CivicPulse.Api` | Migration MySQL connection (`civicpulse_migrator`) for schema `civicpulse` |
| `Security:SessionSigningKey` | `CivicPulse.Api` | Distinct 32-byte Base64 HMAC key used to sign session tokens |
| `Security:FingerprintKey` | `CivicPulse.Api` | Distinct 32-byte Base64 HMAC key used for anonymous reporter fingerprints |
| `Tests:ConnectionString` | `CivicPulse.IntegrationTests` | DML-only MySQL connection for schema `civicpulse_test` |
| `Tests:MigrationConnectionString` | `CivicPulse.IntegrationTests` | Migration MySQL connection for schema `civicpulse_test` |

Optional `CivicPulse.Api` settings: `Admin:Email`, `Admin:Password`, `Admin:DisplayName` (initial administrator bootstrap), and `Demo:Enabled`. Never commit `secrets.json`, `.env*`, SQL dumps, or key material.

Generate two distinct 32-byte Base64 keys (run twice) and store the required secrets:

```powershell
$bytes = New-Object byte[] 32
[System.Security.Cryptography.RandomNumberGenerator]::Create().GetBytes($bytes)
[Convert]::ToBase64String($bytes)
```

```powershell
dotnet user-secrets set "ConnectionStrings:Default" "Server=127.0.0.1;Port=3306;Database=civicpulse;User ID=civicpulse_app;Password=<app-password>;CharSet=utf8mb4" --project backend/src/CivicPulse.Api
dotnet user-secrets set "Security:SessionSigningKey" "<first-base64-key>" --project backend/src/CivicPulse.Api
dotnet user-secrets set "Security:FingerprintKey" "<second-base64-key>" --project backend/src/CivicPulse.Api
dotnet user-secrets set "Tests:ConnectionString" "Server=127.0.0.1;Port=3306;Database=civicpulse_test;User ID=civicpulse_app;Password=<app-password>;CharSet=utf8mb4" --project backend/tests/CivicPulse.IntegrationTests
```

## Setup, Build, and Verification

1. **Restore local .NET tools and frontend dependencies:**

   ```powershell
   dotnet tool restore
   npm ci --prefix frontend
   ```

2. **Integrated production build (Angular SPA + .NET Release build with warnings as errors):**

   ```powershell
   .\scripts\build.ps1
   ```

   Builds the production Angular bundle, copies it to `backend/src/CivicPulse.Api/wwwroot`, and compiles `backend/CivicPulse.slnx` in `Release` configuration.

3. **Full automated check suite (backend unit + integration tests, `dotnet format`, Angular unit tests, ESLint, Prettier):**

   ```powershell
   .\scripts\test.ps1
   ```

4. **End-to-end browser tests (Playwright, run from `frontend/`):**

   ```powershell
   npm --prefix frontend run e2e:smoke
   npm --prefix frontend run e2e
   ```

   To reset the `civicpulse_e2e` schema before full-stack browser runs:

   ```powershell
   .\scripts\reset-e2e-db.ps1
   ```

5. **Regenerate CSS design tokens (after editing `frontend/scripts/generate-tokens.mjs`):**

   ```powershell
   npm --prefix frontend run generate:tokens
   ```

## Running Locally

| Mode | Commands | Application URL |
| :--- | :--- | :--- |
| Development (split servers) | Terminal 1: `dotnet watch run --project backend/src/CivicPulse.Api`<br>Terminal 2: `npm --prefix frontend start` | `https://localhost:4203` (proxies `/api` to `https://localhost:7080`) |
| Integrated (single origin) | `.\scripts\build.ps1`<br>`dotnet run --project backend/src/CivicPulse.Api` | `https://localhost:7080` |

The API launch profile runs under `ASPNETCORE_ENVIRONMENT=Development` and binds `https://localhost:7080` and `http://localhost:5080` (HTTP redirects to HTTPS `7080`). Health probe: `GET /api/v1/health` returns `{"status":"UP"}`.

## Demo Mode

When `Demo:Enabled=true` in the `Development` environment on a loopback host, start-up seeds sample civic data and three demo accounts (`citizen@demo.civicpulse.invalid`, `officer@demo.civicpulse.invalid`, `admin@demo.civicpulse.invalid`) sharing the development-only password:

`CivicPulse-Demo-2026`

Never enable demo mode outside local loopback development or reuse this password for a real account.
