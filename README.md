# CivicPulse

CivicPulse – Smart Civic Grievance and Resolution Management System. A full-stack
platform for reporting, tracking, assigning, and resolving civic issues with
transparent workflows.

## Credit

Business behaviour, seed data shapes (categories, departments, SLA hours) and
Hindi string families are re-implemented from the reference repository
[`ItzHimanshu007/java_pbl`](https://github.com/ItzHimanshu007/java_pbl) at commit
`e0417a7` (PRD D-05, CON-07; TRD Appendix B). No reference source code and no
demonstration photographs are copied. Licensing of that repository and of the
Jaipur locality data remains an open owner item (OI-02, OI-05); locality files
are not shipped until those are closed.

## Demo password

When demo mode is on (`Demo:Enabled=true` in Development on loopback only), the
shared password for the three demo accounts is:

`CivicPulse-Demo-2026`

Documented once here (TRD §30.5). Never use it for a real account.

## Secrets

Application secrets are **not** in this repository. On a developer machine they
live in .NET user-secrets for `backend/src/CivicPulse.Api` (or in `CIVICPULSE_`
environment variables on a shared machine). Required names:

| Setting | Purpose |
|---|---|
| `ConnectionStrings:Default` | MySQL connection for schema `civicpulse` |
| `Security:SessionSigningKey` | 32-byte Base64 session HMAC key |
| `Security:FingerprintKey` | 32-byte Base64 reporter fingerprint key (back up with the database) |

Optional: `Admin:Email`, `Admin:Password`, `Demo:Enabled`. Start-up messages that
name a missing setting refer to this section. Never commit `secrets.json`,
`.env*`, dumps or key material.

## Fresh clone (TRD §30.8)

Only steps that have been run successfully on the developer machine are listed
as ready. Others are marked **Pending**.

1. **Prerequisites** — .NET 10 SDK (see `global.json`), Node.js 22.x LTS, npm,
   Git, trusted ASP.NET HTTPS development certificate
   (`dotnet dev-certs https --trust`). **Verified** on this machine.
2. **MySQL 8.4 LTS** — install server + client tools; bind to `127.0.0.1`;
   `max_allowed_packet=64M`. Schemas `civicpulse`, `civicpulse_test`,
   `civicpulse_e2e` and user `civicpulse_app@localhost`. **Verified** by the
   owner (see `docs/setup/STEP_5_ENVIRONMENT_AUDIT.md`); assistant-side
   `SHOW CREATE DATABASE` / `SELECT VERSION()` still pending IMP-002/003.
3. **Generate two keys** (run twice) and store them with the connection string:

   ```powershell
   $b = New-Object byte[] 32
   [System.Security.Cryptography.RandomNumberGenerator]::Create().GetBytes($b)
   [Convert]::ToBase64String($b)
   ```

   ```powershell
   dotnet user-secrets set "ConnectionStrings:Default" "Server=localhost;Port=3306;Database=civicpulse;User ID=civicpulse_app;Password=<password>;CharSet=utf8mb4" --project backend/src/CivicPulse.Api
   dotnet user-secrets set "Security:SessionSigningKey" "<first key>" --project backend/src/CivicPulse.Api
   dotnet user-secrets set "Security:FingerprintKey" "<second key>" --project backend/src/CivicPulse.Api
   ```

   **Pending** as a documented end-to-end walk-through until migrations and
   demo seed exist (Phase 2+). User-secrets id is already on the Api project.
4. **Restore tools and frontend packages:**

   ```powershell
   dotnet tool restore
   npm ci --prefix frontend
   ```

   **Verified** (`dotnet tool restore`; `npm ci` / `npm install` in `frontend`).
5. **Build (integrated SPA + API):**

   ```powershell
   .\scripts\build.ps1
   ```

   Builds the Angular production bundle, copies it to
   `backend/src/CivicPulse.Api/wwwroot`, then builds the backend Release.
   **Verified** (IMP-048): exit 0, 0 warnings.
6. **Tests (no Playwright):**

   ```powershell
   .\scripts\test.ps1
   ```

   Backend unit + integration, frontend unit, ESLint, Prettier,
   `dotnet format --verify-no-changes`. Playwright stays separate.
   **Verified** (IMP-048): exit 0 on the empty feature set.
7. **Run**

   | Mode | Commands | URL |
   |---|---|---|
   | Development | Terminal 1: `dotnet watch run --project backend/src/CivicPulse.Api`. Terminal 2: `cd frontend; npm start` (port **4203**, SSL, proxy to 7080) | `https://localhost:4203` |
   | Integrated | `.\scripts\build.ps1` then `dotnet run --project backend/src/CivicPulse.Api` | `https://localhost:7080` |

   Full demo sign-in after `Demo:Enabled=true` is **Pending** until demo seed
   (later phase). Health check without the SPA: `GET /api/v1/health` →
   `{"status":"UP"}` (**Verified** via integration tests).

Ports **4200** and **4201** are reserved on this machine and must never be used
by CivicPulse.
