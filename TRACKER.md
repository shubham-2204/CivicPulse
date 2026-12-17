# TRACKER.md

**CivicPulse – Smart Civic Grievance and Resolution Management System**
**Project progress and execution tracker**

## 1. Document control

| Item | Value |
|---|---|
| Document name | TRACKER.md |
| Version | 1.0 |
| Status | Draft, awaiting review and approval by the product owner. In use from 2026-12-14 under the owner’s execution instruction; the owner has not separately approved this tracker. |
| Created | 2026-12-14 |
| Last updated | 2026-12-17 |
| Product | CivicPulse – Smart Civic Grievance and Resolution Management System |
| Product owner | Shubham (as named in [PRD.md](PRD.md) document control) |
| Repository location | C:\Projects\CivicPulse\TRACKER.md (repository root) |
| Baseline | IMPLEMENTATION_PLAN.md v1.0 (authorized as the execution baseline by the owner on 2026-12-14): 11 phases, 196 tasks IMP-001 to IMP-196 |

**Authoritative sources.**

| Source | Governs | Recorded version and status |
|---|---|---|
| [PROJECT_REFERENCE.md](PROJECT_REFERENCE.md) §0 | Approved scope | Scope finalized (2026-12-12) |
| [PRD.md](PRD.md) | Product requirements | v1.1, approved |
| [TRD.md](TRD.md) | Technical rules | v1.3, approved |
| [APP_FLOW.md](APP_FLOW.md) | User journeys | v1.0, approved |
| [DESIGN.md](DESIGN.md) | Presentation | v1.0, approved |
| [DATABASE_SCHEMA.md](DATABASE_SCHEMA.md) | Data | v1.0, **approved** by the product owner on 2026-12-13 at documentation and design level (its own status line was corrected on 2026-12-14, see SN-01). The approval is not a verification: MySQL, EF Core, Oracle provider, migration and runtime behaviour stay unverified and open |
| [IMPLEMENTATION_PLAN.md](IMPLEMENTATION_PLAN.md) | Order, task IDs, dependencies, priorities, verification, phase exits | v1.0, authorized as the execution baseline by the owner’s instruction of 2026-12-14 (plan Section 1 Status line); the plan’s open items stay open |

**Purpose.** This file is the day-to-day record of actual execution progress and evidence for the 196 tasks of the implementation plan. It records what has really been done and proved, and nothing else.

**Scope.** It records task status, evidence, blockers, pending decisions, phase-gate evidence and a change history. It does not restate requirements, technical rules, designs, data definitions or the plan.

**Authority.** This tracker does not override any source document. It never changes a requirement, task, dependency, priority, phase, exit criterion or decision. If it disagrees with a source, the source wins and the disagreement is recorded in section 8 for the owner. Requirement-to-task traceability stays in [IMPLEMENTATION_PLAN.md](IMPLEMENTATION_PLAN.md) §14 and is not duplicated here.

## 2. Project overview

| Aspect | Value | Source |
|---|---|---|
| Product | CivicPulse, a Smart Civic Grievance and Resolution Management System | PRD, PROJECT_REFERENCE |
| Technology | Angular single-page application, ASP.NET Core on .NET, MySQL | TRD (versions are recorded there) |
| Run environment | localhost | TRD, plan §1 |
| Scope | Jaipur, 12 zones, 116 localities | PROJECT_REFERENCE §0; PRD BR-LOC-02 |
| Languages | Hindi and English | PROJECT_REFERENCE §0; PRD |

Nothing about the product is defined here. The sources above are the only authority.

## 3. Executive dashboard

Baseline as of 2026-12-14. At the initial baseline recorded on 2026-12-14, no code had been written, built or run, and no task had evidence.

| Measure | Value |
|---|---|
| Total phases | 11 (Phase 0 to Phase 10) |
| Total tasks | 196 (IMP-001 to IMP-196; every registered task, including any withdrawn) |
| Withdrawn tasks | 0 (none; a separate disposition that needs the owner’s explicit approval, plan §20.3; see section 12) |
| Active tasks | 196 (total tasks − withdrawn tasks) |
| Not started | 153 |
| In progress | 0 |
| Blocked | 1 |
| Implemented awaiting verification | 0 |
| Verified | 42 |
| Accepted | 0 |
| Completed (Verified + Accepted, active tasks only) | 42 |
| Overall completion | 21.4% (42 of 196 active tasks) |
| Reconciliation | The six status counts add up to the active tasks, and active tasks + withdrawn tasks = total tasks (153 + 0 + 1 + 0 + 42 + 0 = 196, and 196 + 0 = 196) |
| Current phase | Phase 2, Database and persistence. Phase 0 gate IMP-027 Verified 2026-12-17; TRD spike dispositions applied. §4.2 remains deferred. BLK-11 remains open until image pipeline (IMP-108) under S07-B. Next: IMP-052. |
| Current milestone | None established (m1 to m6 are proposals under PD-03 and are unconfirmed) |
| Open blockers | 9 (section 7; BLK-01, BLK-10 resolved; BLK-12 closed; BLK-11 still open) |
| Open decision and issue items | 36 rows in section 8 needing attention (OI-04 closed by IMP-004 record); most still need an owner decision |
| Last update | 2026-12-17 |

**Formula.** Active tasks = total tasks − withdrawn tasks. Completion % = (Verified + Accepted among active tasks) ÷ active tasks × 100. Total tasks counts every registered task, including withdrawn ones; the six status counts and the completion figure cover active tasks only. Every active task counts equally. There are no weights, no estimates and no partial credit for In progress or Implemented awaiting verification. Withdrawn tasks stay visible in the register, the withdrawal record (section 5.12) and the change history.

**Status vocabulary.** Exactly six execution statuses are used, as defined in plan §20.1: Not started, In progress, Blocked, Implemented awaiting verification, Verified, Accepted. No other status or percent-complete label is used. **Withdrawn is not an execution status.** It is a separate disposition, recorded in the Withdrawal column of the register (section 5) and in the withdrawal record (section 5.12). Section 12 explains how the two interact.

## 4. Phase-wise progress

| Phase | Name | Total tasks | Withdrawn | Not started | In progress | Blocked | Awaiting verification | Verified | Accepted | Phase status |
|---|---|---|---|---|---|---|---|---|---|---|
| 0 | Prerequisites and technical verification | 35 | 0 | 8 | 0 | 1 | 0 | 26 | 0 | In progress |
| 1 | Foundation | 15 | 0 | 0 | 0 | 0 | 0 | 15 | 0 | In progress |
| 2 | Database and persistence | 16 | 0 | 15 | 0 | 0 | 0 | 1 | 0 | In progress |
| 3 | Authentication, sessions and security | 18 | 0 | 18 | 0 | 0 | 0 | 0 | 0 | Not started |
| 4 | Shared frontend foundation and design system | 17 | 0 | 17 | 0 | 0 | 0 | 0 | 0 | Not started |
| 5 | Core citizen workflows | 28 | 0 | 28 | 0 | 0 | 0 | 0 | 0 | Not started |
| 6 | Administrator workflows | 11 | 0 | 11 | 0 | 0 | 0 | 0 | 0 | Not started |
| 7 | Officer workflows | 10 | 0 | 10 | 0 | 0 | 0 | 0 | 0 | Not started |
| 8 | Community, maps and supporting views | 15 | 0 | 15 | 0 | 0 | 0 | 0 | 0 | Not started |
| 9 | Integration and end-to-end verification | 18 | 0 | 18 | 0 | 0 | 0 | 0 | 0 | Not started |
| 10 | Final quality and acceptance | 13 | 0 | 13 | 0 | 0 | 0 | 0 | 0 | Not started |
|  | **Total** | **196** | **0** | **177** | **0** | **2** | **2** | **15** | **0** |  |

**Reading the table.** Total tasks counts every registered task of the phase, including withdrawn ones. For each phase, Total tasks = Withdrawn + the six status columns, and the status columns cover active tasks only.

**Phase status** is one of: Not started (no active task has left Not started), In progress (at least one active task has started and no exit decision is recorded), Exit decided (the owner’s exit decision is recorded in section 10). It is never inferred from task counts alone: a phase exits only through the criteria and owner review recorded in section 10.

## 5. Task register

All 196 tasks, in plan order, copied from [IMPLEMENTATION_PLAN.md](IMPLEMENTATION_PLAN.md) §19. ID, phase, title, priority and blocking status are the plan’s and are changed only by the plan. Only Status, Withdrawal, Evidence / Blocker and Last updated are changed here, under the rules of section 12. Task descriptions, dependencies and verification wording are in plan §8.

**Status and Withdrawal are two different fields.** Status holds one of the six execution statuses of plan §20.1. Withdrawal holds None (every task, at the initial baseline recorded on 2026-12-14) or Withdrawn (with the record number WD-nn of section 5.12), and is set only with the product owner’s explicit approval. A withdrawn task keeps its row, its IMP number and its original information; it is not a seventh status. A task marked Withdrawn is excluded from the active-task counts and from the completion figure (section 3).

### 5.1 Phase 0 — Prerequisites and technical verification

| Task ID | Phase | Task | Priority | Blocking status | Status | Withdrawal | Evidence / Blocker | Last updated |
|---|---|---|---|---|---|---|---|---|
| IMP-001 | 0 | Obtain product-owner review of this plan | P0 | Blocking: gates Phase 1 start | Verified | None | Verified 2026-12-14 (Level 1, owner decision). The product owner’s written instruction of 2026-12-14 states: "My instruction to begin implementation is authorization to use IMPLEMENTATION_PLAN as the execution baseline." Recorded in the plan (Section 1 Status line and the change-log row "1.0 (execution baseline and port amendment)"). It authorizes the plan as the baseline; it does not approve or close any open item, provisional assumption or owner decision. Evidence row in 9.1. | 2026-12-14 |
| IMP-002 | 0 | Install MySQL Server 8.4 LTS on the developer machine | P0 | Blocking: OI-04, every database task | Verified | None | Verified 2026-12-17 (Level 5). Prior service/binary/listen evidence 2026-12-14 plus SELECT VERSION() = 8.4.13 via civicpulse_app login-path. Evidence in 9.1 and spikes log mysql-imp002-004-20261217-103225.txt. | 2026-12-17 |
| IMP-003 | 0 | Create the three schemas and the least-privilege account | P0 | Blocking: every database task | Verified | None | Verified 2026-12-17 (Level 5). SHOW CREATE DATABASE for civicpulse, civicpulse_test, civicpulse_e2e: utf8mb4 / utf8mb4_0900_as_ci; grants ALL on those three only. Depends on IMP-002 Verified. Evidence in 9.1. | 2026-12-17 |
| IMP-004 | 0 | Verify and record the MySQL server settings the schema relies on | P0 | Blocking: OI-04 stays open until recorded | Verified | None | Verified 2026-12-17 (Level 5). As civicpulse_app: version 8.4.13; max_allowed_packet 67108864 (≥64 MiB); sql_mode contains STRICT_TRANS_TABLES; transaction_isolation server default REPEATABLE-READ (app must set READ COMMITTED per TD-11); innodb_lock_wait_timeout 50; innodb_redo_log_capacity 104857600; character_set_server utf8mb4; collation_server utf8mb4_0900_ai_ci (databases use utf8mb4_0900_as_ci); bind_address 127.0.0.1; port 3306. OI-04 closed by this record. Evidence in 9.1. | 2026-12-17 |
| IMP-005 | 0 | Verify the .NET, Node and Git toolchain | P0 | Blocking: Phase 1 | Verified | None | Verified 2026-12-14 (Level 5). dotnet --list-sdks: 6.0.428, 9.0.316, 10.0.204, 10.0.403 (dotnet --version in the repository resolves 10.0.403); node v22.23.2 (satisfies ^22.22.3); npm 10.9.8; git 2.53.0.windows.1; dotnet dev-certs https --check --trust: a trusted certificate was found (CN=localhost, IsHttpsDevelopmentCertificate true, valid 2026-03-13 to 2027-03-13). Global dotnet-ef 10.0.5 is installed and is not used (the local manifest pins 10.0.16; not yet created). No global.json exists; SDK pinning is not decided here. Evidence row in 9.1. | 2026-12-14 |
| IMP-006 | 0 | Prepare the throw-away spike project | P0 | Blocking: S-01 to S-16 | Verified | None | Verified 2026-12-14. Created outside the repository, in C:\Projects\CivicPulse-spikes\: CivicPulse.Spikes (.NET 10 console referencing Microsoft.EntityFrameworkCore 10.0.16, MySql.EntityFrameworkCore 10.0.12, SkiaSharp 4.159.0, BCrypt.Net-Next 4.2.1, Respawn 7.0.0, with a UserSecretsId) and spike-web (Angular workspace from @angular/cli 22.3.1, ng new --skip-install --skip-git; its package.json still has the generator’s caret ranges, exact pins and npm install are IMP-007). Nothing restored or built yet. git status in the repository lists no spike file. Delete the whole folder after the spikes. Evidence row in 9.1. | 2026-12-14 |
| IMP-007 | 0 | Run spike S-16: pinned package install check | P0 | Blocking: Phase 1 foundation | Verified | None | Verified 2026-12-14 (Level 5). S-16 Passed. run-s16.ps1 (kept outside the repo in C:\Projects\CivicPulse-spikes\): dotnet restore exit 0 with no NuGet warnings; resolved Microsoft.EntityFrameworkCore 10.0.16, MySql.EntityFrameworkCore 10.0.12, SkiaSharp 4.159.0, BCrypt.Net-Next 4.2.1, Respawn 7.0.0 and transitive MySql.Data 26.10.0. npm install with the TRD pins exit 0 (419 packages), no ERESOLVE or peer messages, npm ls --all exit 0, every pinned package installed at its pin (Angular 22.3.3 line, CLI/build 22.3.1, TypeScript 6.0.3, Transloco 8.4.1, Leaflet 1.9.4, markercluster 2.0.0, ESLint 10.17.0, angular-eslint 22.8.0, Prettier 3.10.2, Playwright 1.66.0); no overrides, --force or --legacy-peer-deps. One non-blocking transitive deprecation notice (dts-resolver 3.0.0). Proves installability and declared peers only, not behaviour (S-09). Evidence row in 9.1. | 2026-12-14 |
| IMP-008 | 0 | Run spike S-01: migration, CHECK constraints and collation with the Oracle provider | P0 | Blocking: Phase 2 | Verified | None | Verified 2026-12-17 (Level 5). S-01 Passed via CreateTables DDL (CHECK + utf8mb4_0900_as_ci). Log C:\Projects\CivicPulse-spikes\logs\s01-20261217-105137.txt. Evidence in 9.1 and 10.2. | 2026-12-17 |
| IMP-009 | 0 | Run spike S-02: row locks, lock-timeout and deadlock error numbers | P0 | Blocking: Phase 2 transaction foundation | Verified | None | Verified 2026-12-17. S-02 Passed. | 2026-12-17 |
| IMP-010 | 0 | Run spike S-03: HasData seed of 9 departments and 16 categories | P0 | Blocking: Phase 2 seed | Verified | None | Verified 2026-12-17. S-03 Passed. | 2026-12-17 |
| IMP-011 | 0 | Run spike S-04: Devanagari text under utf8mb4_0900_as_ci | P1 | Blocking: the Phase 0 gate record (outcome only); informs Phase 5 search | Verified | None | Verified 2026-12-17. S-04 Passed. | 2026-12-17 |
| IMP-012 | 0 | Run spike S-05: EF.Functions.Like with escape character ! | P1 | Blocking: the Phase 0 gate record (outcome only); informs Phase 5 lists | Verified | None | Verified 2026-12-17. S-05 Passed. | 2026-12-17 |
| IMP-013 | 0 | Run spike S-06: LONGBLOB round-trip of 6 MiB | P0 | Blocking: Phase 5 evidence storage | Verified | None | Verified 2026-12-17. S-06 Passed. | 2026-12-17 |
| IMP-014 | 0 | Run spike S-07: SkiaSharp header-only dimensions and metadata removal | P0 | Blocking: Phase 5 evidence pipeline | Blocked | None | **S-07 outcome Failed (unchanged).** Owner disposition 2026-12-17 **S07-B** (Variant B untagged decode). IMP-015 may proceed under that disposition; BLK-11 remains open until pipeline work/TRD amendment complete. Original cell: Blocked 2026-12-14: S-07 FAILED on check 3 (metadata markers); checks 1 and 2 passed. Spike harness C:\Projects\CivicPulse-spikes\CivicPulse.Spikes (dotnet run -c Release -- s07; SkiaSharp 4.159.0, .NET 10.0.15, Windows); output log C:\Projects\CivicPulse-spikes\logs\s07-*.txt. PASSED: header-only width/height/format for JPEG and PNG 4900x2400 (decoder never called; header read 0.01 ms, 0.0 to 0.1 MiB, against a full decode of 29 to 54 ms and about 45 MiB); JPEG header patched to 20000x20000 and a PNG IHDR 20000x20000 stub rejected as DimensionsExceeded in under 0.05 ms with 0.0 MiB, no decode (a decode would need about 1525 MiB); six boundary cases (5000x2400, 4000x3000 accepted; 5000x2401, 5001x100, 100x5001, 4000x3001 rejected). FAILED: decoding into a surface that keeps the codec’s colour space and re-encoding (variant A) leaves an APP2 colour profile in JPEG output (sRGB and Display-P3 inputs) and an iCCP chunk in PNG output (Display-P3 input); the encoder writes it itself, it is not the input’s profile. Every hostile marker of the input (EXIF with GPS, XMP, comment, eXIf, tEXt, iTXt, zTXt, trailing bytes) was removed in all variants. Decoding into an untagged surface (variant B) passed all four fixtures (none of APP1, APP2, COM, eXIf, iCCP, tEXt, iTXt, zTXt, trailing bytes); decoding into an explicit sRGB surface (variant C) still wrote APP2 in JPEG. Failed outcome stays Failed. Disposition: TRD 15.4 step 3 says the pipeline must be changed before release if a marker survives; variant B is the candidate change, but TRD 33.5 requires the owner to decide (BLK-11). IMP-015 and IMP-108 depend on this. Evidence rows in 9.1. | 2026-12-14 |
| IMP-015 | 0 | Run spike S-08: SkiaSharp edge cases | P0 | Blocking: Phase 5 evidence pipeline | Verified | None | Verified 2026-12-17 (Level 5). S-08 Passed under S07-B Variant B. S-07 outcome remains Failed. | 2026-12-17 |
| IMP-016 | 0 | Run spike S-09: CSP with Angular 22, Leaflet, markercluster and Transloco in integrated mode | P0 | Blocking: Phase 3 headers and Phase 4 shell | Verified | None | Blocked 2026-12-14: S-09 FAILED on two points; everything else passed. Harness (outside the repo): C:\Projects\CivicPulse-spikes\CivicPulse.Spikes.Web (TRD 11.5 host on https://localhost:7080, started and stopped by the driver only), spike-web (Angular 22.3.3 zoneless, Transloco 8.4.1, Leaflet 1.9.4, markercluster 2.0.0) and spike-web\s09.mjs (Playwright 1.66.0 driving the installed Chrome with a fresh temporary profile); log C:\Projects\CivicPulse-spikes\logs\s09-20261215-002029.txt; 83 checks, 77 passed, 6 failed. PASSED: for / and /officer/dashboard the header nonce equals ngCspNonce and every nonce attribute in the body, differs between two requests, no __CP_ token remains; Cache-Control no-store, Vary Cookie, no ETag, no Last-Modified, conditional request returns 200; /index.html returns the same page; HEAD has no body; /missing.js and unknown /api paths return 404 without the entry page (the latter application/problem+json); hostile cookie text is never copied; a template with a missing or repeated token stops start-up; in Chrome the map, tiles, clusters, marker icons from self, runtime EN/HI switching, client navigation and the deep link all work and all <style> elements carry the nonce. FAILED 1 (TRD design, 2 checks): the real Angular production build puts the nonce token on 6 elements (3 when critical CSS inlining is off), so the TRD rule that each token appears exactly once makes the host refuse the real build at start-up (the CLI copies the ngCspNonce value onto every script, link and style tag it emits). FAILED 2 (TR-05, 4 checks): Leaflet 1.9.4 loads a data: GIF (its built-in empty image, used when tiles are aborted or removed, 85 to 87 events per run) and the TRD policy forbids data: in img-src, so the browser reports CSP violations (functionality is unaffected). Assigning L.Util.emptyImageUrl does nothing because Leaflet’s TileLayer uses a closure variable. Re-declaring the three private TileLayer methods that use it (_abortLoading, _removeTile, _tileReady) with a same-origin GIF removed every violation in both builds; it relies on Leaflet private API. Other findings: leaflet.markercluster 2.0.0 is an ES module (import { MarkerClusterGroup }, no L.markerClusterGroup factory, CSS only in dist/MarkerCluster.Default.css) and ships Leaflet-2 typings, so @types/leaflet.markercluster 1.5.6 named in the TRD does not apply and a cast was needed with @types/leaflet 1.9.x; with a catch-all SPA endpoint UseRouting must be called after UseStaticFiles, or static files are skipped. Failed outcome stays Failed. Disposition 2026-12-17: S09-NONCE-MULTI; S09-LEAFLET-DEP-PATCH; S09-MC-ESM. **Re-run 2026-12-17 Passed 79/79** (log s09-20261217-104849.txt); first-run Failed retained as history. TRD draft awaiting owner apply; BLK-12 open until then. Evidence rows in 9.1. | 2026-12-17 |
| IMP-017 | 0 | Run spike S-10: Photon request and fallback | P1 | Blocking: the Phase 0 gate record (outcome only); an unreachable service is recorded and the gazetteer fallback applies | Verified | None | Verified 2026-12-17 (Level 5). S-10 Passed (Photon + gazetteer fallback). | 2026-12-17 |
| IMP-018 | 0 | Run spike S-11: duplicate-key error number | P0 | Blocking: Phase 3 registration races | Verified | None | Verified 2026-12-17. S-11 Passed. | 2026-12-17 |
| IMP-019 | 0 | Run spike S-12: DATETIME(6) as UTC | P0 | Blocking: Phase 2 mapping | Verified | None | Verified 2026-12-17. S-12 Passed. | 2026-12-17 |
| IMP-020 | 0 | Run spike S-13: GroupBy with COUNT(DISTINCT) and paged Skip/Take | P1 | Blocking: the Phase 0 gate record (outcome only); informs Phase 8 | Verified | None | Verified 2026-12-17. S-13 Passed. | 2026-12-17 |
| IMP-021 | 0 | Run spike S-14: Respawn between tests | P0 | Blocking: Phase 2 test fixture | Verified | None | Verified 2026-12-17. S-14 Passed. | 2026-12-17 |
| IMP-022 | 0 | Run spike S-15: cookies and antiforgery in both run modes | P0 | Blocking: Phase 3 cookies and CSRF | Verified | None | Verified 2026-12-17. S-15 Passed (HttpClient core); browser dual-mode noted as OBS. | 2026-12-17 |
| IMP-023 | 0 | Probe MySQL acceptance of the two CHECK constraints on foreign-key columns | P0 | Blocking: Phase 2 constraints | Verified | None | Verified 2026-12-17. Probe Passed. | 2026-12-17 |
| IMP-024 | 0 | Probe provider emission of schema features DATABASE_SCHEMA flags as unverified | P0 | Blocking: Phase 2 mapping | Verified | None | Verified 2026-12-17. Probe Passed. | 2026-12-17 |
| IMP-025 | 0 | Probe enum literal conversion (DBO-03) | P0 | Blocking: Phase 2 mapping | Verified | None | Verified 2026-12-17. Probe Passed with DBO-03 observation (default stores member names). | 2026-12-17 |
| IMP-026 | 0 | Probe the worst-case photograph write | P1 | Blocking: the Phase 0 gate record (outcome only); an owner decision is needed only if a limit is hit | Verified | None | Verified 2026-12-17. Probe Passed (20 MiB). | 2026-12-17 |
| IMP-027 | 0 | Phase 0 gate: review all spike and probe results | P0 | Blocking: Phase 2 and every later task that relies on a Failed or Not run item (they stay Blocked or Conditional); the Phase 0 exit also needs all 20 checks executed | Verified | None | Verified 2026-12-17 (Level 5 gate record). Owner proceeded: all 20 outcomes + IMP-004; TRD amendments applied; §4.2 remains deferred. docs/setup/IMP027_GATE_RECORD_DRAFT.md. | 2026-12-17 |
| IMP-028 | 0 | Track OI-02: third-party licence and terms review | P2 | Conditional: blocks public or shared use only | Not started | None | None | 2026-12-14 |
| IMP-029 | 0 | Track OI-05: locality data provenance decision | P1 | Blocking: the shipped gazetteer file and every real-data locality feature | Not started | None | None | 2026-12-14 |
| IMP-030 | 0 | Track TA-03, TA-04 and TA-05 owner confirmation | P1 | Conditional: community tasks may proceed with isolation (TRD §33.2) | Not started | None | None | 2026-12-14 |
| IMP-031 | 0 | Record owner decisions on the open APP_FLOW issues | P1 | Conditional: per issue, see Section 18 | Not started | None | None | 2026-12-14 |
| IMP-032 | 0 | Confirm the URL syntax and error-kind names proposed by this plan (AF-07) | P1 | Conditional: needed before the first list screen and SCR-17 | Not started | None | None | 2026-12-14 |
| IMP-033 | 0 | Obtain the design wording and brand decisions (DO-05 to DO-09, DA-13) | P1 | Conditional: needed before final screen wording and Hindi sign-off | Not started | None | None | 2026-12-14 |
| IMP-034 | 0 | Obtain the owner decisions on DATABASE_SCHEMA open items | P1 | Conditional: DBO-01 and DBO-07 affect Phase 5 behaviour only | Not started | None | None | 2026-12-14 |
| IMP-035 | 0 | Track the planned documents RULES.md and TRACKER.md | P2 | Non-blocking: TRD §28 and §29 apply meanwhile | Not started | None | None | 2026-12-14 |

### 5.2 Phase 1 — Foundation

| Task ID | Phase | Task | Priority | Blocking status | Status | Withdrawal | Evidence / Blocker | Last updated |
|---|---|---|---|---|---|---|---|---|
| IMP-036 | 1 | Establish the repository-level build files | P0 | Blocking: every build | Verified | None | Verified 2026-12-14 (Level 5 for the three checks of the plan Verification column; started under the owner deviation of 2026-12-14, plan section 7.3, before IMP-027). Created global.json (SDK 10.0.100, rollForward latestFeature, no prerelease), Directory.Build.props (net10.0, Nullable, ImplicitUsings, TreatWarningsAsErrors, built-in analyzers, GenerateDocumentationFile with CS1591 off so IDE0005 runs in the build), Directory.Packages.props (13 packages of TRD 4.1 and 4.3), CodeMetricsConfig.txt (CA1502: 15), .config/dotnet-tools.json (dotnet-ef 10.0.16), .editorconfig, .gitattributes (text=auto eol=lf, images and fonts binary); .gitignore extended with secrets.json, .env.*, dist/, .angular/, the API wwwroot, test-results, playwright-report, civicpulse-*.sql and certificate or key files. Owner decisions of 2026-12-14 recorded: G-30 eol=lf, G-02 C# 120 and TypeScript 100, G-01 threshold 15. Open finding SN-05 (Microsoft.IdentityModel.JsonWebTokens 8.25.0 pulls a vulnerable transitive package). Evidence row in 9.1. | 2026-12-14 |
| IMP-037 | 1 | Create the backend solution and the six projects | P0 | Blocking: all backend work | Verified | None | Verified 2026-12-14 (Level 3, build passed, which is the level the plan names for this task; started under the owner deviation, plan section 7.3). Created backend/CivicPulse.slnx with CivicPulse.Domain, .Application, .Infrastructure, .Api (src) and CivicPulse.UnitTests, .IntegrationTests (tests). References as TRD 6.2: Domain none; Application to Domain; Infrastructure to Application and Domain; Api to all three; UnitTests to Application and Domain; IntegrationTests to Api. No package reference exists in any project (Microsoft.EntityFrameworkCore for Application arrives with IMP-051; test packages with IMP-046). Api has a one-line Program.cs placeholder so the web project has an entry point; IMP-043 replaces it. Evidence row in 9.1. | 2026-12-14 |
| IMP-038 | 1 | Add the architecture tests | P0 | Non-blocking: guards later work | Verified | None | Verified 2026-12-14 (Level 4, tests passed, the level of Phase 1; started under the owner deviation, plan section 7.3). Added 11 tests in CivicPulse.UnitTests/Architecture (xunit.v3 4.0.4, runner and Test.Sdk from the central versions; the project is an Exe as xunit v3 requires): project references of each production project against the TRD 6.2 table (4 cases); Domain has no package or framework reference; Application references no package except Microsoft.EntityFrameworkCore and no ASP.NET Core framework; controllers do not name CivicPulseDbContext; no DateTime or DateTimeOffset Now, UtcNow or Today in production code (comments ignored); FingerprintKey appears only in HmacReporterFingerprint.cs and SecretsStartupValidator.cs (neither exists yet, so the rule is completed in Phase 3 as the plan says); a guard test that the scan sees Api/Program.cs. Each rule was shown to fail once with a temporary violation and was reverted (9.1). Supporting changes: global.json selects the Microsoft.Testing.Platform runner, because the .NET 10 SDK refuses VSTest for xunit v3 (use dotnet test --project); .editorconfig turns CA1707 off for backend/tests only, because TRD 27.1 names tests with underscores. Evidence row in 9.1. | 2026-12-14 |
| IMP-039 | 1 | Implement the Domain value sets, limits and exception hierarchy | P0 | Blocking: Phases 2 to 8 | Verified | None | Verified 2026-12-15 (Level 4, tests passed; started under the owner deviation, plan section 7.3). Created ComplaintStatus, UserRole, EvidencePurpose, ComplaintEventCode, Priority, ThemePreference and Language with PascalCase members and *Literal helpers that map to the exact DB 14.4 (and 8.8) stored strings; Limits with every constant named by IMP-039 and TRD 6.3 (PhotoMaxBytes = 5,242,880 per TA-01); ErrorCode value type; AppException with ValidationException (optional field list), ForbiddenException, NotFoundException and ConflictException. ErrorCodes catalogue is IMP-040. Evidence row in 9.1. | 2026-12-15 |
| IMP-040 | 1 | Implement ErrorCodes and the message catalogue | P0 | Blocking: all use cases | Verified | None | Verified 2026-12-16 (Level 4, tests passed; started under the owner deviation, plan section 7.3). Created ErrorClass, ErrorEntry, ErrorCodes (all 38 TRD 8.4 rows with English detail and error class, including TA-09), and MessageCatalogue. Unit tests assert set equality with TRD 8.4, English text, class, uniqueness, TA-09 classifications, and MessageCatalogue resolution. Hindi SPA keys remain IMP-087. Evidence row in 9.1. | 2026-12-16 |
| IMP-041 | 1 | Implement the pure calculators | P0 | Non-blocking: parallel with other Phase 1 work | Verified | None | Verified 2026-12-16 (Level 4, tests passed; owner deviation plan 7.3). PriorityCalculator.For (Closed→Low; 1/2–4/≥5 bands), ProgressPercent.For (0/25/50/85/100/0), SlaCalculator.DueAt (max(1,hours)) and IsOverdue (strictly after; open statuses only), GeoDistance.MetresBetween (R=6,371,000) and BoundingBox (antimeridian wrap, polar full lon). Evidence row in 9.1. | 2026-12-16 |
| IMP-042 | 1 | Implement text, reference and search helpers | P0 | Non-blocking: parallel | Verified | None | Verified 2026-12-16 (Level 4, tests passed; owner deviation plan 7.3). NoteRules (trim ≥5, submitted ≤1000, UTF-16/TA-02), ReferenceNumber (CP-year-12 hex + 1–40 lookup), IRandomSource with CryptoRandomSource and FakeRandomSource, LikePattern.Contains (escape !, first 120), CsvCell.Safe/Quote/Format. Evidence row in 9.1. | 2026-12-16 |
| IMP-043 | 1 | Create the Api composition root and configuration binding | P0 | Blocking: later Api tasks | Verified | None | Verified 2026-12-16 (Level 4; owner deviation 7.3). Program.cs composition root; TRD 24.2 options + ValidateOnStart; config order appsettings → env file → user-secrets → CIVICPULSE_ → CLI; TimeProvider, IRandomSource, MessageCatalogue singletons; UserSecretsId; empty secret keys in appsettings. Evidence in 9.1. | 2026-12-16 |
| IMP-044 | 1 | Implement correlation id, exception handler and JSON conventions | P0 | Blocking: all endpoints | Verified | None | Verified 2026-12-16. CorrelationIdMiddleware; ProblemDetailsExceptionHandler (RFC 9457 + code/traceId); JSON camelCase/upper-snake enums/UTC Z; SuppressModelStateInvalidFilter; 1 MiB Kestrel body limit; UnauthenticatedException. Evidence in 9.1. | 2026-12-16 |
| IMP-045 | 1 | Implement API-01 health endpoint | P2 | Non-blocking | Verified | None | Verified 2026-12-16. GET /api/v1/health → {"status":"UP"}, Cache-Control no-store, no DB. Integration test Passed. Evidence in 9.1. | 2026-12-16 |
| IMP-046 | 1 | Set up the unit and integration test projects | P0 | Blocking: all tests | Verified | None | Verified 2026-12-16. UnitTests: NSubstitute, TimeProvider.Testing, coverlet; IntegrationTests: xunit v3, Mvc.Testing, coverlet, CivicPulseApiFactory; Req traits in use; health + correlation integration tests. Evidence in 9.1. | 2026-12-16 |
| IMP-047 | 1 | Create the Angular workspace | P0 | Blocking: all frontend work | Verified | None | Verified 2026-12-17 (Level 4; owner deviation plan 7.3). frontend/ from @angular/cli 22.3.1: zoneless provideZonelessChangeDetection, Vitest 5.1.2 + vite 7.2.4, Angular 22.3.3 / CLI-build 22.3.1, TypeScript ~6.0.3, ESLint 10.17.0, angular-eslint 22.8.0, typescript-eslint 8.76.0 (eslint 10 peer), Prettier 3.10.2, @types/node 22.20.8 (test helper only), .npmrc legacy-peer-deps, port 4203 SSL + proxy secure:false → 7080, budgets 600kB/1MB, inlineCritical false, ngCspNonce + __CP_LANG__/__CP_THEME__ placeholders, TRD 7.1 folders + e2e/.gitkeep, i18n stubs, eslint bans bypassSecurityTrust* / [innerHTML] / no-outerhtml + template a11y + no-explicit-any. Evidence in 9.1. | 2026-12-17 |
| IMP-048 | 1 | Create scripts/build.ps1 and scripts/test.ps1 | P0 | Blocking: definition of ready for acceptance | Verified | None | Verified 2026-12-17 (Level 4; owner deviation plan 7.3). scripts/build.ps1: ng build production → copy dist/frontend/browser to Api wwwroot → dotnet build -c Release -warnaserror. scripts/test.ps1: dotnet test, dotnet format --verify-no-changes, ng test, eslint, prettier --check (Playwright separate). Both exit 0 on empty feature set. Evidence in 9.1. | 2026-12-17 |
| IMP-049 | 1 | Set up the golden JSON contract-test infrastructure | P1 | Non-blocking | Verified | None | Verified 2026-12-17 (Level 4; owner deviation plan 7.3). contracts/golden/health.get.json; IntegrationTests GoldenJson.AssertMatchesAsync + GetHealth_MatchesGoldenSnapshot; frontend HealthResponse + testing/golden.ts loader + load-golden.spec.ts. Changed status UP→DOWN failed frontend fixture tests once (restored). Hand-written TS interfaces, no generator. Evidence in 9.1. | 2026-12-17 |
| IMP-050 | 1 | Create the README skeleton | P1 | Non-blocking: finalised in Phase 10 | Verified | None | Verified 2026-12-17 (Level 3 for documented steps that were executed; owner deviation plan 7.3). README extended with demo password once, Secrets section, fresh-clone steps of TRD 30.8; only verified steps unmarked Pending (MySQL assistant checks, full secrets walk-through, demo sign-in still Pending). Evidence in 9.1. | 2026-12-17 |

### 5.3 Phase 2 — Database and persistence

| Task ID | Phase | Task | Priority | Blocking status | Status | Withdrawal | Evidence / Blocker | Last updated |
|---|---|---|---|---|---|---|---|---|
| IMP-051 | 2 | Wire EF Core and the application database context | P0 | Blocking: all persistence | Verified | None | Verified 2026-12-17 (Level 4). Added MySql.EntityFrameworkCore 10.0.12 to Infrastructure and Microsoft.EntityFrameworkCore 10.0.16 to Application; IApplicationDbContext port; empty CivicPulseDbContext with UTC DateTime conventions (datetime(6) + UtcDateTimeConverter); SessionTimeZoneInterceptor SET time_zone='+00:00'; MySqlConnectionNormalizer forces CharSet utf8mb4; DI AddCivicPulsePersistence wired from Api Program. Integration test opens civicpulse_test and asserts session +00:00, utf8mb4, DATABASE()=civicpulse_test. Evidence in 9.1. | 2026-12-17 |
| IMP-052 | 2 | Implement the account entities | P0 | Blocking: Phase 3 | Not started | None | None | 2026-12-14 |
| IMP-053 | 2 | Implement the complaint entities | P0 | Blocking: Phase 5 | Not started | None | None | 2026-12-14 |
| IMP-054 | 2 | Write the Fluent configuration for departments, categories, users and login_sessions | P0 | Blocking: initial migration | Not started | None | None | 2026-12-14 |
| IMP-055 | 2 | Write the Fluent configuration for complaints | P0 | Blocking: initial migration | Not started | None | None | 2026-12-14 |
| IMP-056 | 2 | Write the Fluent configuration for complaint_evidence and evidence_content | P0 | Blocking: initial migration | Not started | None | None | 2026-12-14 |
| IMP-057 | 2 | Write the Fluent configuration for complaint_events, administration_events and complaint_supports | P0 | Blocking: initial migration | Not started | None | None | 2026-12-14 |
| IMP-058 | 2 | Implement the catalogue seed | P0 | Blocking: Phase 5 catalogue | Not started | None | None | 2026-12-14 |
| IMP-059 | 2 | Generate and review the initial migration | P0 | Blocking: Phase 3 onward | Not started | None | None | 2026-12-14 |
| IMP-060 | 2 | Apply migrations at start-up | P0 | Blocking: Phase 3 start-up | Not started | None | None | 2026-12-14 |
| IMP-061 | 2 | Prove migrations apply on a schema that already holds rows | P1 | Non-blocking | Not started | None | None | 2026-12-14 |
| IMP-062 | 2 | Implement the transaction and row-lock foundation | P0 | Blocking: Phases 3 and 5 | Not started | None | None | 2026-12-14 |
| IMP-063 | 2 | Build the database integration-test fixture | P0 | Blocking: all integration tests | Not started | None | None | 2026-12-14 |
| IMP-064 | 2 | Test every database constraint by direct SQL | P0 | Non-blocking: guards the schema | Not started | None | None | 2026-12-14 |
| IMP-065 | 2 | Test type and mapping round trips | P0 | Non-blocking | Not started | None | None | 2026-12-14 |
| IMP-066 | 2 | Verify the index inventory against the migration | P1 | Non-blocking | Not started | None | None | 2026-12-14 |

### 5.4 Phase 3 — Authentication, sessions and security

| Task ID | Phase | Task | Priority | Blocking status | Status | Withdrawal | Evidence / Blocker | Last updated |
|---|---|---|---|---|---|---|---|---|
| IMP-067 | 3 | Implement password hashing and the password rule | P0 | Blocking: API-03, API-04, API-43 | Not started | None | None | 2026-12-14 |
| IMP-068 | 3 | Implement SecretsStartupValidator | P0 | Blocking: the host cannot start without it | Not started | None | None | 2026-12-14 |
| IMP-069 | 3 | Implement HmacReporterFingerprint | P0 | Blocking: Phase 5 anonymity | Not started | None | None | 2026-12-14 |
| IMP-070 | 3 | Implement session tokens and the per-request authentication handler | P0 | Blocking: all protected endpoints | Not started | None | None | 2026-12-14 |
| IMP-071 | 3 | Implement the five cookies exactly as TRD §11.1 states | P0 | Blocking: sign-in, CSRF | Not started | None | None | 2026-12-14 |
| IMP-072 | 3 | Implement CSRF protection | P0 | Blocking: all unsafe endpoints | Not started | None | None | 2026-12-14 |
| IMP-073 | 3 | Implement API-02 session bootstrap | P0 | Blocking: SPA start-up | Not started | None | None | 2026-12-14 |
| IMP-074 | 3 | Implement API-03 citizen registration | P0 | Blocking: citizen journeys | Not started | None | None | 2026-12-14 |
| IMP-075 | 3 | Implement API-04 sign-in | P0 | Blocking: all protected journeys | Not started | None | None | 2026-12-14 |
| IMP-076 | 3 | Implement API-05 sign-out | P0 | Blocking: sign-out journey | Not started | None | None | 2026-12-14 |
| IMP-077 | 3 | Implement API-06 language and theme switch | P1 | Non-blocking | Not started | None | None | 2026-12-14 |
| IMP-078 | 3 | Implement the authorisation layers | P0 | Blocking: every endpoint | Not started | None | None | 2026-12-14 |
| IMP-079 | 3 | Implement ComplaintAccessPolicy | P0 | Blocking: Phase 5 detail | Not started | None | None | 2026-12-14 |
| IMP-080 | 3 | Implement SecurityHeadersMiddleware | P0 | Blocking: SPA hosting | Not started | None | None | 2026-12-14 |
| IMP-081 | 3 | Implement SPA hosting and nonce delivery | P0 | Blocking: integrated mode | Not started | None | None | 2026-12-14 |
| IMP-082 | 3 | Implement validation of the remaining settings | P0 | Non-blocking | Not started | None | None | 2026-12-14 |
| IMP-083 | 3 | Implement BootstrapAdministrator and the StartupSequence order | P0 | Blocking: administrator journeys | Not started | None | None | 2026-12-14 |
| IMP-084 | 3 | Complete the Phase 3 security test suite | P0 | Non-blocking: exit criterion | Not started | None | None | 2026-12-14 |

### 5.5 Phase 4 — Shared frontend foundation and design system

| Task ID | Phase | Task | Priority | Blocking status | Status | Withdrawal | Evidence / Blocker | Last updated |
|---|---|---|---|---|---|---|---|---|
| IMP-085 | 4 | Implement the design tokens | P0 | Blocking: every component | Not started | None | None | 2026-12-14 |
| IMP-086 | 4 | Implement theme, text size and PreferenceService | P1 | Non-blocking | Not started | None | None | 2026-12-14 |
| IMP-087 | 4 | Set up Transloco and the translation files | P0 | Blocking: all screens | Not started | None | None | 2026-12-14 |
| IMP-088 | 4 | Implement the core frontend services | P0 | Blocking: all API use | Not started | None | None | 2026-12-14 |
| IMP-089 | 4 | Implement routing and guards | P0 | Blocking: all screens | Not started | None | None | 2026-12-14 |
| IMP-090 | 4 | Build actions, icons and skip link | P0 | Non-blocking | Not started | None | None | 2026-12-14 |
| IMP-091 | 4 | Build the form components | P0 | Non-blocking | Not started | None | None | 2026-12-14 |
| IMP-092 | 4 | Build the status and labelling components | P0 | Non-blocking | Not started | None | None | 2026-12-14 |
| IMP-093 | 4 | Build containers and data display | P0 | Non-blocking | Not started | None | None | 2026-12-14 |
| IMP-094 | 4 | Build overlays, messages and states | P0 | Conditional: loading wording and treatment depend on AF-05 | Not started | None | None | 2026-12-14 |
| IMP-095 | 4 | Build timeline, stepper, progress meter and action panel | P0 | Non-blocking | Not started | None | None | 2026-12-14 |
| IMP-096 | 4 | Build the filter bar and bar list | P1 | Non-blocking | Not started | None | None | 2026-12-14 |
| IMP-097 | 4 | Build the application shell (SCR-00) | P0 | Conditional: AF-06 and AF-11 pending owner confirmation | Not started | None | None | 2026-12-14 |
| IMP-098 | 4 | Build SCR-17 error and notice pages | P0 | Conditional: error-kind names depend on AF-07 confirmation | Not started | None | None | 2026-12-14 |
| IMP-099 | 4 | Implement the accessibility foundation | P0 | Conditional: DA-13 reading awaits owner confirmation | Not started | None | None | 2026-12-14 |
| IMP-100 | 4 | Implement the responsive layout system | P0 | Non-blocking | Not started | None | None | 2026-12-14 |
| IMP-101 | 4 | Set up frontend and end-to-end test infrastructure | P0 | Non-blocking | Not started | None | None | 2026-12-14 |

### 5.6 Phase 5 — Core citizen workflows

| Task ID | Phase | Task | Priority | Blocking status | Status | Withdrawal | Evidence / Blocker | Last updated |
|---|---|---|---|---|---|---|---|---|
| IMP-102 | 5 | Implement the Complaint entity behaviour and ComplaintStateMachine | P0 | Blocking: all workflow endpoints | Not started | None | None | 2026-12-14 |
| IMP-103 | 5 | Implement ComplaintLockService and ComplaintScope | P0 | Blocking: workflow endpoints and lists | Not started | None | None | 2026-12-14 |
| IMP-104 | 5 | Implement API-07 service catalogue | P0 | Non-blocking | Not started | None | None | 2026-12-14 |
| IMP-105 | 5 | Implement the gazetteer loader, validation and ZoneResolver | P1 | Conditional: the shipped file is blocked by OI-05 | Not started | None | None | 2026-12-14 |
| IMP-106 | 5 | Implement API-08 zones and API-13 locality search | P1 | Conditional: real results need OI-05; TA-05 provisional | Not started | None | None | 2026-12-14 |
| IMP-107 | 5 | Implement the geocoder, API-14 and API-15 | P1 | Non-blocking: external service may fail by design | Not started | None | None | 2026-12-14 |
| IMP-108 | 5 | Implement the image sanitiser and EvidenceService | P0 | Blocking: submit and resolve | Not started | None | None | 2026-12-14 |
| IMP-109 | 5 | Implement ReporterIdentity and the anonymous account | P1 | Non-blocking | Not started | None | None | 2026-12-14 |
| IMP-110 | 5 | Implement API-16 duplicate suggestions | P1 | Non-blocking | Not started | None | None | 2026-12-14 |
| IMP-111 | 5 | Implement API-17 complaint submission (T-01) | P0 | Blocking: all complaint workflows | Not started | None | None | 2026-12-14 |
| IMP-112 | 5 | Implement API-18 edit refusal | P0 | Non-blocking | Not started | None | None | 2026-12-14 |
| IMP-113 | 5 | Implement the shared list pipeline with API-19 and API-20 | P1 | Non-blocking | Not started | None | None | 2026-12-14 |
| IMP-114 | 5 | Implement API-23 complaint detail and the private timeline | P0 | Blocking: detail screen | Not started | None | None | 2026-12-14 |
| IMP-115 | 5 | Implement API-24 evidence bytes | P0 | Non-blocking | Not started | None | None | 2026-12-14 |
| IMP-116 | 5 | Implement API-30 to API-33 citizen actions | P0 | Non-blocking | Not started | None | None | 2026-12-14 |
| IMP-117 | 5 | Implement API-37 community support (backend) | P1 | Conditional: TA-04 provisional | Not started | None | None | 2026-12-14 |
| IMP-118 | 5 | Implement API-11 and API-12 profile and preferences | P2 | Non-blocking | Not started | None | None | 2026-12-14 |
| IMP-119 | 5 | Build SCR-03 Register and SCR-04 Sign-in | P0 | Conditional: AF-04 return behaviour stays as approved landing page | Not started | None | None | 2026-12-14 |
| IMP-120 | 5 | Build the map wrapper, pin picker and device-location service | P0 | Non-blocking | Not started | None | None | 2026-12-14 |
| IMP-121 | 5 | Build SCR-16 Account | P2 | Non-blocking | Not started | None | None | 2026-12-14 |
| IMP-122 | 5 | Build the image uploader, camera capture and thumbnails | P1 | Non-blocking | Not started | None | None | 2026-12-14 |
| IMP-123 | 5 | Build SCR-05 Report an issue (four-step wizard) | P0 | Conditional: AF-03 owner decision before step navigation | Not started | None | None | 2026-12-14 |
| IMP-124 | 5 | Build the duplicate suggestions and Same issue linking | P1 | Conditional: placement depends on AF-03 | Not started | None | None | 2026-12-14 |
| IMP-125 | 5 | Build the submission acknowledgement | P0 | Non-blocking | Not started | None | None | 2026-12-14 |
| IMP-126 | 5 | Build SCR-07 My reports | P1 | Conditional: AF-01 post-delete destination (open) and AF-07 syntax | Not started | None | None | 2026-12-14 |
| IMP-127 | 5 | Build SCR-06 Complaint detail | P0 | Non-blocking | Not started | None | None | 2026-12-14 |
| IMP-128 | 5 | Build the citizen action panels | P0 | Conditional: AF-01 post-delete destination (open) and DO-06 wording | Not started | None | None | 2026-12-14 |
| IMP-129 | 5 | Run the Phase 5 integration and end-to-end tests | P0 | Non-blocking: exit criterion | Not started | None | None | 2026-12-14 |

### 5.7 Phase 6 — Administrator workflows

| Task ID | Phase | Task | Priority | Blocking status | Status | Withdrawal | Evidence / Blocker | Last updated |
|---|---|---|---|---|---|---|---|---|
| IMP-130 | 6 | Implement API-25 assign and reassign (T-02, T-03) | P0 | Blocking: officer workflow | Not started | None | None | 2026-12-14 |
| IMP-131 | 6 | Implement API-26 reject (T-04) | P0 | Non-blocking | Not started | None | None | 2026-12-14 |
| IMP-132 | 6 | Implement API-22 all-complaints queue | P0 | Non-blocking | Not started | None | None | 2026-12-14 |
| IMP-133 | 6 | Implement API-42 to API-45 officer management | P0 | Non-blocking | Not started | None | None | 2026-12-14 |
| IMP-134 | 6 | Implement API-39 administrator dashboard | P1 | Non-blocking | Not started | None | None | 2026-12-14 |
| IMP-135 | 6 | Build SCR-12 All reports | P0 | Conditional: AF-07 URL syntax | Not started | None | None | 2026-12-14 |
| IMP-136 | 6 | Build SCR-13 Officers | P0 | Non-blocking | Not started | None | None | 2026-12-14 |
| IMP-137 | 6 | Build SCR-11 Administrator dashboard | P1 | Conditional: AF-02 tile destinations | Not started | None | None | 2026-12-14 |
| IMP-138 | 6 | Build the administrator action panels in SCR-06 | P0 | Non-blocking | Not started | None | None | 2026-12-14 |
| IMP-139 | 6 | Verify the administration_events behaviour | P1 | Non-blocking | Not started | None | None | 2026-12-14 |
| IMP-140 | 6 | Run the Phase 6 authorisation, concurrency and end-to-end tests | P0 | Non-blocking: exit criterion | Not started | None | None | 2026-12-14 |

### 5.8 Phase 7 — Officer workflows

| Task ID | Phase | Task | Priority | Blocking status | Status | Withdrawal | Evidence / Blocker | Last updated |
|---|---|---|---|---|---|---|---|---|
| IMP-141 | 7 | Implement API-27 start work and API-28 progress update (T-05, T-06) | P0 | Blocking: officer workflow | Not started | None | None | 2026-12-14 |
| IMP-142 | 7 | Implement API-29 resolve with repair evidence (T-07) | P0 | Blocking: closure workflow | Not started | None | None | 2026-12-14 |
| IMP-143 | 7 | Implement API-21 assigned work | P0 | Non-blocking | Not started | None | None | 2026-12-14 |
| IMP-144 | 7 | Implement API-40 officer dashboard | P1 | Non-blocking | Not started | None | None | 2026-12-14 |
| IMP-145 | 7 | Build SCR-15 My work | P0 | Conditional: AF-07 URL syntax | Not started | None | None | 2026-12-14 |
| IMP-146 | 7 | Build SCR-14 Officer dashboard | P1 | Conditional: AF-02 tile destinations | Not started | None | None | 2026-12-14 |
| IMP-147 | 7 | Build the officer action panels in SCR-06 | P0 | Non-blocking | Not started | None | None | 2026-12-14 |
| IMP-148 | 7 | Build the officer view after the citizen's decision | P1 | Non-blocking | Not started | None | None | 2026-12-14 |
| IMP-149 | 7 | Test officer access restrictions and concurrency | P0 | Non-blocking | Not started | None | None | 2026-12-14 |
| IMP-150 | 7 | Run the Phase 7 lifecycle integration and end-to-end tests | P0 | Non-blocking: exit criterion | Not started | None | None | 2026-12-14 |

### 5.9 Phase 8 — Community, maps and supporting views

| Task ID | Phase | Task | Priority | Blocking status | Status | Withdrawal | Evidence / Blocker | Last updated |
|---|---|---|---|---|---|---|---|---|
| IMP-151 | 8 | Implement CommunityQuery with priority and ranking | P1 | Conditional: TA-03, TA-04 and TA-05 provisional until the owner confirms them | Not started | None | None | 2026-12-14 |
| IMP-152 | 8 | Implement API-34, API-35 and API-36 | P1 | Conditional: TA-03 to TA-05 | Not started | None | None | 2026-12-14 |
| IMP-153 | 8 | Implement API-38 role-scoped insights | P2 | Non-blocking | Not started | None | None | 2026-12-14 |
| IMP-154 | 8 | Implement API-09 public statistics and API-10 public tracking | P1 | Non-blocking | Not started | None | None | 2026-12-14 |
| IMP-155 | 8 | Implement API-41 CSV export | P2 | Non-blocking | Not started | None | None | 2026-12-14 |
| IMP-156 | 8 | Build the area selection control | P1 | Conditional: OI-05, TA-05 and AF-07 | Not started | None | None | 2026-12-14 |
| IMP-157 | 8 | Build SCR-08 Community map and nearby feed | P1 | Conditional: AF-11, TA-03 to TA-05 | Not started | None | None | 2026-12-14 |
| IMP-158 | 8 | Build SCR-09 Community issue summary | P1 | Conditional: TA-04 | Not started | None | None | 2026-12-14 |
| IMP-159 | 8 | Build SCR-10 Insights | P2 | Non-blocking | Not started | None | None | 2026-12-14 |
| IMP-160 | 8 | Build SCR-02 Track a complaint | P1 | Non-blocking | Not started | None | None | 2026-12-14 |
| IMP-161 | 8 | Build SCR-01 Home | P1 | Conditional: AF-06, DO-03 | Not started | None | None | 2026-12-14 |
| IMP-162 | 8 | Wire the CSV links | P2 | Non-blocking | Not started | None | None | 2026-12-14 |
| IMP-163 | 8 | Verify the SLA, overdue and priority display | P1 | Non-blocking | Not started | None | None | 2026-12-14 |
| IMP-164 | 8 | Implement optional demo data | P2 | Non-blocking | Not started | None | None | 2026-12-14 |
| IMP-165 | 8 | Run the Phase 8 privacy and community tests | P0 | Non-blocking: exit criterion | Not started | None | None | 2026-12-14 |

### 5.10 Phase 9 — Integration and end-to-end verification

| Task ID | Phase | Task | Priority | Blocking status | Status | Withdrawal | Evidence / Blocker | Last updated |
|---|---|---|---|---|---|---|---|---|
| IMP-166 | 9 | Complete the golden JSON contract snapshots | P0 | Non-blocking | Not started | None | None | 2026-12-14 |
| IMP-167 | 9 | Run the endpoint inventory test | P0 | Non-blocking | Not started | None | None | 2026-12-14 |
| IMP-168 | 9 | Run the authorisation matrix (PERM-01 to PERM-48) | P0 | Non-blocking | Not started | None | None | 2026-12-14 |
| IMP-169 | 9 | Run the full lifecycle failure-scenario suite | P0 | Non-blocking | Not started | None | None | 2026-12-14 |
| IMP-170 | 9 | Run the concurrency suite 20 times | P0 | Conditional: forced-deadlock cases depend on S-02 outcome | Not started | None | None | 2026-12-14 |
| IMP-171 | 9 | Run the atomicity (fault-injection) tests | P0 | Non-blocking | Not started | None | None | 2026-12-14 |
| IMP-172 | 9 | Run the anonymity and privacy tests | P0 | Non-blocking | Not started | None | None | 2026-12-14 |
| IMP-173 | 9 | Run the visibility-of-deleted tests | P0 | Non-blocking | Not started | None | None | 2026-12-14 |
| IMP-174 | 9 | Run the start-up and refusal tests | P0 | Non-blocking | Not started | None | None | 2026-12-14 |
| IMP-175 | 9 | Verify session, cookies and CSRF in integrated mode | P0 | Conditional: S-09 and S-15 outcomes | Not started | None | None | 2026-12-14 |
| IMP-176 | 9 | Verify evidence handling end to end | P0 | Non-blocking | Not started | None | None | 2026-12-14 |
| IMP-177 | 9 | Verify the development and integrated run modes | P1 | Non-blocking | Not started | None | None | 2026-12-14 |
| IMP-178 | 9 | Run the 30 documented journeys in English and Hindi | P0 | Non-blocking | Not started | None | None | 2026-12-14 |
| IMP-179 | 9 | Verify the responsive behaviour | P1 | Conditional: product-owner or reviewer judgement on appearance | Not started | None | None | 2026-12-14 |
| IMP-180 | 9 | Verify localisation | P1 | Conditional: Hindi wording approval (DO-05) | Not started | None | None | 2026-12-14 |
| IMP-181 | 9 | Verify supported browsers | P1 | Non-blocking | Not started | None | None | 2026-12-14 |
| IMP-182 | 9 | Verify backup and restore | P1 | Non-blocking | Not started | None | None | 2026-12-14 |
| IMP-183 | 9 | Produce the traceability and regression report | P0 | Non-blocking: exit criterion | Not started | None | None | 2026-12-14 |

### 5.11 Phase 10 — Final quality and acceptance

| Task ID | Phase | Task | Priority | Blocking status | Status | Withdrawal | Evidence / Blocker | Last updated |
|---|---|---|---|---|---|---|---|---|
| IMP-184 | 10 | Run the build and test gates of the definition of ready for acceptance | P0 | Blocking: acceptance | Not started | None | None | 2026-12-14 |
| IMP-185 | 10 | Verify the PRD acceptance criteria | P0 | Blocking: acceptance | Not started | None | None | 2026-12-14 |
| IMP-186 | 10 | Verify the APP_FLOW journeys and issue status | P0 | Non-blocking | Not started | None | None | 2026-12-14 |
| IMP-187 | 10 | Verify the design against the running application | P0 | Conditional: visual judgement by the product owner | Not started | None | None | 2026-12-14 |
| IMP-188 | 10 | Run the database validation sweep VC-01 to VC-45 | P0 | Conditional: VC-41 to VC-45 need owner decisions | Not started | None | None | 2026-12-14 |
| IMP-189 | 10 | Run dependency, secrets and header scans | P0 | Non-blocking | Not started | None | None | 2026-12-14 |
| IMP-190 | 10 | Run the manual accessibility checklist | P0 | Conditional: needs a reviewer with assistive technology | Not started | None | None | 2026-12-14 |
| IMP-191 | 10 | Run the performance smoke | P1 | Non-blocking | Not started | None | None | 2026-12-14 |
| IMP-192 | 10 | Verify a fresh clone setup following the README | P1 | Non-blocking | Not started | None | None | 2026-12-14 |
| IMP-193 | 10 | Review code quality against the standards | P1 | Non-blocking | Not started | None | None | 2026-12-14 |
| IMP-194 | 10 | Reconcile RULES.md and the tracker | P2 | Conditional: RULES.md does not exist | Not started | None | None | 2026-12-14 |
| IMP-195 | 10 | Record OI-02 status and the known limitations | P0 | Non-blocking | Not started | None | None | 2026-12-14 |
| IMP-196 | 10 | Obtain product-owner acceptance and mark the milestone | P0 | Blocking: final acceptance | Not started | None | None | 2026-12-14 |

### 5.12 Withdrawal record

One row per withdrawn task. A row is added only after the product owner has explicitly approved the withdrawal in writing (plan §20.3: removing or merging a task needs the owner’s approval, and the number stays in the register with the reason). The task keeps its row in section 5 with its IMP number and original information; this record adds the reason, the approval evidence and the dates. IMP numbers are never renumbered or reused.

| Withdrawal ID | Task ID | Original phase | Original title | Original priority | Original blocking status | Status when withdrawn | Withdrawal reason | Owner approval evidence | Owner approval date | Date recorded |
|---|---|---|---|---|---|---|---|---|---|---|
| — | — | — | — | — | — | — | — | — | — | — |

At the initial baseline recorded on 2026-12-14, no task had been withdrawn. The row above is a placeholder, not a record.

## 6. Current phase and next actions

**Current phase: Phase 0 — Prerequisites and technical verification.** Status at the initial baseline recorded on 2026-12-14: Not started; current status is shown in the dashboard (section 3) and the phase table (section 4). At that date no repository evidence showed otherwise: the repository held documents only, and MySQL was not installed when the TRD inspected the machine.

**Purpose.** Install and verify the environment the TRD says is missing (MySQL Server 8.4 LTS, OI-04), run the sixteen Day-1 spike checks S-01 to S-16 and four additional provider probes raised by DATABASE_SCHEMA.md, and collect the owner decisions that the plan depends on, before any feature work starts.

**Entry condition.** This plan has been reviewed by the product owner (IMPLEMENTATION_PLAN status moves from Draft to Approved by the owner, not by this document).

**Exit criteria** (plan §7.2, verbatim in section 10):

1. MySQL 8.4 LTS is installed and verified (server version, max_allowed_packet of at least 64 MiB, the three schemas, the least-privilege account) and the result is recorded (OI-04 is closed only by that record).
2. Each of S-01 to S-16 has been actually executed and its outcome documented as Passed or Failed with the evidence. A spike recorded as Not run keeps Phase 0 open: a Not run check is never runtime verified.
3. The four database probes (CHECK on foreign-key columns, provider emission of flagged schema features, enum literal conversion, worst-case photograph write) have each been actually executed and their outcome documented as Passed or Failed with the evidence. A probe recorded as Not run keeps Phase 0 open.
4. Gate record: the Phase 0 gate task depends on all 20 checks (S-01 to S-16, the four probes) and on the MySQL verification record, and lists each item individually as Passed, Failed or Not run (a missing outcome counts as Not run). The record is complete when every item has an outcome, even if some are Failed or Not run; a complete record is not a passed gate and does not by itself close Phase 0. It is never recorded as passed because a subset passed.
5. Failed outcomes: every Failed outcome stays Failed (it is never relabelled Passed to close the phase) and has its disposition recorded: the fallback that the approved source documents, applied exactly as the source specifies, or an owner decision recorded as unresolved (the plan makes none of these decisions). The later tasks that rely on a Failed item are listed and stay Blocked or Conditional. Phase 0 does not require every check to pass; it requires every check to have been executed and every Failed outcome to have its disposition recorded.
6. The Phase 0 gate task records which Phase 1 to 10 tasks are unblocked, which stay Conditional or Blocked, and which need an owner decision, and the owner has reviewed the record.

**Next tasks in plan order.** Phase 0 tasks IMP-001 to IMP-035 with their recorded dependencies. A task is not startable merely because it is next: it needs every listed dependency Verified, and any open item it touches stays open. IMP-001 states that no implementation task other than environment preparation starts before the plan is approved; the plan does not enumerate which tasks count as environment preparation (see SN-03).

| Task ID | Task | Priority | Blocking status | Depends on | Dependency state | Owner action |
|---|---|---|---|---|---|---|
| IMP-001 | Obtain product-owner review of this plan | P0 | Blocking: gates Phase 1 start | — | No task dependency listed | Done 2026-12-14 (see 9.1) |
| IMP-002 | Install MySQL Server 8.4 LTS on the developer machine | P0 | Blocking: OI-04, every database task | — | No task dependency listed | — |
| IMP-003 | Create the three schemas and the least-privilege account | P0 | Blocking: every database task | IMP-002 | Waits for IMP-002 (each must be Verified) | — |
| IMP-004 | Verify and record the MySQL server settings the schema relies on | P0 | Blocking: OI-04 stays open until recorded | IMP-003 | Waits for IMP-003 (each must be Verified) | — |
| IMP-005 | Verify the .NET, Node and Git toolchain | P0 | Blocking: Phase 1 | — | No task dependency listed | — |
| IMP-006 | Prepare the throw-away spike project | P0 | Blocking: S-01 to S-16 | IMP-005 | All listed dependencies Verified | — |
| IMP-007 | Run spike S-16: pinned package install check | P0 | Blocking: Phase 1 foundation | IMP-006 | All listed dependencies Verified | — |
| IMP-008 | Run spike S-01: migration, CHECK constraints and collation with the Oracle provider | P0 | Blocking: Phase 2 | IMP-004, IMP-007 | Waits for IMP-004 (each must be Verified) | — |
| IMP-009 | Run spike S-02: row locks, lock-timeout and deadlock error numbers | P0 | Blocking: Phase 2 transaction foundation | IMP-004, IMP-007 | Waits for IMP-004 (each must be Verified) | — |
| IMP-010 | Run spike S-03: HasData seed of 9 departments and 16 categories | P0 | Blocking: Phase 2 seed | IMP-008 | Waits for IMP-008 (each must be Verified) | — |
| IMP-011 | Run spike S-04: Devanagari text under utf8mb4_0900_as_ci | P1 | Blocking: the Phase 0 gate record (outcome only); informs Phase 5 search | IMP-008 | Waits for IMP-008 (each must be Verified) | — |
| IMP-012 | Run spike S-05: EF.Functions.Like with escape character ! | P1 | Blocking: the Phase 0 gate record (outcome only); informs Phase 5 lists | IMP-008 | Waits for IMP-008 (each must be Verified) | — |
| IMP-013 | Run spike S-06: LONGBLOB round-trip of 6 MiB | P0 | Blocking: Phase 5 evidence storage | IMP-004, IMP-008 | Waits for IMP-004, IMP-008 (each must be Verified) | — |
| IMP-014 | Run spike S-07: SkiaSharp header-only dimensions and metadata removal | P0 | Blocking: Phase 5 evidence pipeline | IMP-007 | All listed dependencies Verified | — |
| IMP-015 | Run spike S-08: SkiaSharp edge cases | P0 | Blocking: Phase 5 evidence pipeline | IMP-014 | Waits for IMP-014 (each must be Verified) | — |
| IMP-016 | Run spike S-09: CSP with Angular 22, Leaflet, markercluster and Transloco in integrated mode | P0 | Blocking: Phase 3 headers and Phase 4 shell | IMP-007 | All listed dependencies Verified | — |
| IMP-017 | Run spike S-10: Photon request and fallback | P1 | Blocking: the Phase 0 gate record (outcome only); an unreachable service is recorded and the gazetteer fallback applies | IMP-007 | All listed dependencies Verified | — |
| IMP-018 | Run spike S-11: duplicate-key error number | P0 | Blocking: Phase 3 registration races | IMP-008 | Waits for IMP-008 (each must be Verified) | — |
| IMP-019 | Run spike S-12: DATETIME(6) as UTC | P0 | Blocking: Phase 2 mapping | IMP-008 | Waits for IMP-008 (each must be Verified) | — |
| IMP-020 | Run spike S-13: GroupBy with COUNT(DISTINCT) and paged Skip/Take | P1 | Blocking: the Phase 0 gate record (outcome only); informs Phase 8 | IMP-008 | Waits for IMP-008 (each must be Verified) | — |
| IMP-021 | Run spike S-14: Respawn between tests | P0 | Blocking: Phase 2 test fixture | IMP-010 | Waits for IMP-010 (each must be Verified) | — |
| IMP-022 | Run spike S-15: cookies and antiforgery in both run modes | P0 | Blocking: Phase 3 cookies and CSRF | IMP-007 | All listed dependencies Verified | — |
| IMP-023 | Probe MySQL acceptance of the two CHECK constraints on foreign-key columns | P0 | Blocking: Phase 2 constraints | IMP-008 | Waits for IMP-008 (each must be Verified) | — |
| IMP-024 | Probe provider emission of schema features DATABASE_SCHEMA flags as unverified | P0 | Blocking: Phase 2 mapping | IMP-008 | Waits for IMP-008 (each must be Verified) | — |
| IMP-025 | Probe enum literal conversion (DBO-03) | P0 | Blocking: Phase 2 mapping | IMP-008 | Waits for IMP-008 (each must be Verified) | — |
| IMP-026 | Probe the worst-case photograph write | P1 | Blocking: the Phase 0 gate record (outcome only); an owner decision is needed only if a limit is hit | IMP-013 | Waits for IMP-013 (each must be Verified) | — |
| IMP-027 | Phase 0 gate: review all spike and probe results | P0 | Blocking: Phase 2 and every later task that relies on a Failed or Not run item (they stay Blocked or Conditional); the Phase 0 exit also needs all 20 checks executed | IMP-004, IMP-008, IMP-009, IMP-010, IMP-011, IMP-012, IMP-013, IMP-014, IMP-015, IMP-016, IMP-017, IMP-018, IMP-019, IMP-020, IMP-021, IMP-022, IMP-007, IMP-023, IMP-024, IMP-025, IMP-026 | Waits for IMP-004, IMP-008, IMP-009, IMP-010, IMP-011, IMP-012, IMP-013, IMP-014, IMP-015, IMP-016, IMP-017, IMP-018, IMP-019, IMP-020, IMP-021, IMP-022, IMP-023, IMP-024, IMP-025, IMP-026 (each must be Verified) | — |
| IMP-028 | Track OI-02: third-party licence and terms review | P2 | Conditional: blocks public or shared use only | — | No task dependency listed | Owner input or decision |
| IMP-029 | Track OI-05: locality data provenance decision | P1 | Blocking: the shipped gazetteer file and every real-data locality feature | — | No task dependency listed | Owner input or decision |
| IMP-030 | Track TA-03, TA-04 and TA-05 owner confirmation | P1 | Conditional: community tasks may proceed with isolation (TRD §33.2) | — | No task dependency listed | Owner input or decision |
| IMP-031 | Record owner decisions on the open APP_FLOW issues | P1 | Conditional: per issue, see Section 18 | IMP-001 | All listed dependencies Verified | Owner input or decision |
| IMP-032 | Confirm the URL syntax and error-kind names proposed by this plan (AF-07) | P1 | Conditional: needed before the first list screen and SCR-17 | IMP-001 | All listed dependencies Verified | Owner input or decision |
| IMP-033 | Obtain the design wording and brand decisions (DO-05 to DO-09, DA-13) | P1 | Conditional: needed before final screen wording and Hindi sign-off | IMP-001 | All listed dependencies Verified | Owner input or decision |
| IMP-034 | Obtain the owner decisions on DATABASE_SCHEMA open items | P1 | Conditional: DBO-01 and DBO-07 affect Phase 5 behaviour only | IMP-001 | All listed dependencies Verified | Owner input or decision |
| IMP-035 | Track the planned documents RULES.md and TRACKER.md | P2 | Non-blocking: TRD §28 and §29 apply meanwhile | — | No task dependency listed | Owner input or decision |

At the initial baseline recorded on 2026-12-14, every task above was Not started. This describes the initial baseline only; current task states are shown in the register (section 5) and the dashboard (section 3).

## 7. Blockers and dependencies

Blocker IDs (BLK-nn) are this tracker’s own labels for the blockers the plan records in §5.5, plus the plan-review entry condition. At the initial baseline recorded on 2026-12-14, each was open and none had been resolved; the Status column is the current state. No blocker is invented.

| Blocker ID | Description | Affected tasks | Owner / action required | Status | Evidence / reference |
|---|---|---|---|---|---|
| BLK-01 | MySQL Server 8.4 LTS is not installed (OI-04) | IMP-002 to IMP-004 and every task that needs a real database (Phase 2 to 10 integration tests) | Developer installs and verifies MySQL; the IMP-004 record closes OI-04 | Resolved 2026-12-17 | Plan 5.5; TRD OI-04. Closed by IMP-002/003/004 Verified (SELECT VERSION, SHOW CREATE DATABASE, settings + bind_address 127.0.0.1). |
| BLK-02 | Provider and toolchain capability unproven (TR-01): the 16 spikes S-01 to S-16 and four database probes have not been run | IMP-007 to IMP-027 and the Phase 2 persistence tasks until IMP-027 has a complete 20-item record; tasks that rely on a Failed or Not run item stay Blocked or Conditional | Execute and record all 20 checks; record the disposition of every Failed outcome (documented fallback, or unresolved owner decision) | Open | Plan §5.5, §16.5; TRD §33.5 |
| BLK-03 | Locality data provenance (OI-05, DBO-05) | IMP-105, IMP-106, IMP-156 (shipped gazetteer, real locality search, zone results); production start-up | Owner decision (section 8) | Open | Plan §5.5, §18.1 |
| BLK-04 | TA-03, TA-04, TA-05 are provisional and unapproved | IMP-151 (confirmation of community behaviour) | Owner confirms or corrects; may follow the TRD if isolated meanwhile | Open | Plan §5.5, §18.2 |
| BLK-05 | AF-03 wizard rules undecided | IMP-123, IMP-124 | Owner decision (section 8) | Open | Plan §5.5, §18.3 |
| BLK-06 | AF-07 URL syntax rests on plan proposals PD-01 and PD-02 | IMP-089, IMP-126, IMP-156 | Owner confirms or changes the proposals (IMP-032) | Open | Plan §5.5, §18.7 |
| BLK-07 | DBO-01, DBO-02, DBO-06, DBO-07 undecided | IMP-111 (reference collision), IMP-133 (administration note), IMP-003 (account rights), IMP-087 and IMP-114 (REPORTED translation) | Owner or TRD owner decides (section 8) | Open | Plan §5.5, §18.5 |
| BLK-08 | DO-05 to DO-09 and DA-13 undecided | Final Hindi and interface wording and brand assets: IMP-033, IMP-085, IMP-087, IMP-090, IMP-097, IMP-128, IMP-180, IMP-187 | Owner decides; placeholders are marked provisional meanwhile | Open | Plan §5.5, §18.4 |
| BLK-09 | OI-02 licence and terms review not done | IMP-028, IMP-195; any public, shared or redistributed use (a localhost demonstration is not gated) | Owner or reviewer completes the review | Open | Plan §5.5, §18.1 |
| BLK-10 | The implementation plan has not been reviewed by the product owner | IMP-001; the Phase 0 entry condition; Phase 1 start (IMP-001 “gates Phase 1 start”) | Owner reviews and approves the plan, or returns corrections | Resolved 2026-12-14 | Plan 7.2, IMP-001. Resolved by the owner’s instruction of 2026-12-14 authorizing the plan as the execution baseline (see 9.1). It is not a review of the plan’s open items. |
| BLK-11 | Spike S-07 failed for the straightforward re-encode: the encoder itself writes a colour profile (JPEG APP2, PNG iCCP) when the decoded surface carries a colour space, which breaks the TRD 15.4 rule that no marker survives. Decoding into an untagged surface removed every marker in the test (variant B) | IMP-014, IMP-015 (depends on IMP-014), IMP-108 (image sanitiser), the Phase 0 gate record IMP-027 | Owner decision under TRD 33.5 and TR-01 | **Disposition recorded 2026-12-17 (blocker open until IMP-014/015/108 complete under the disposition).** Owner approved **S07-B**: production pipeline = Variant B (untagged-surface decode). **S-07 spike outcome remains Failed** (25/30); it is not relabelled Passed. TRD §15.4 amended 2026-12-17 for S07-B. | IMP-014 register cell; section 9.1; section 10.2; owner chat 2026-12-17; docs/setup/PHASE0_DECISION_REPORT.md; TRD.md |
| BLK-12 | Spike S-09 failed on two points (details in the IMP-016 register cell): (a) nonce token exactly-once vs Angular multi-copy; (b) Leaflet data: GIF vs CSP; (c) markercluster 2.0.0 ESM/typings | IMP-016; IMP-027; Phase 3 headers/entry page; Phase 4 shell; Phase 8 map; CSP-violation tests | Owner decisions under TRD 33.5 and TR-01 | **Closed 2026-12-17.** Dispositions applied; S-09 re-run Passed; TRD amendments written into TRD.md. | IMP-016 register cell; section 9.1; owner chat 2026-12-17; docs/setup/PHASE0_DECISION_REPORT.md; docs/setup/TRD_AMENDMENTS_DRAFT_S09_S07.md |

Task-to-task dependencies are listed per task in plan §8. A task whose dependency is not Verified is not started; record the unmet dependency in its Evidence / Blocker cell.

## 8. Pending owner decisions and open issues

Open items of the approved sources and the proposals of the plan, with the status each source records. At the initial baseline recorded on 2026-12-14, nothing here was marked resolved and no decision had been recorded; the Current status column is the current state. The last column says what is needed; rows where the owner does not decide (an implementer decision or an evidence-only closure) are counted separately in the dashboard.

| ID | Decision / issue | Source | Affected tasks | Current status | Required owner action |
|---|---|---|---|---|---|
| OI-02 | Third-party licence and terms review (Oracle MySQL connector and provider, Esri World Imagery tiles, Photon, reference-repository licence status) | TRD §33.6; plan §18.1 | IMP-028, IMP-195 | Open. Needed before any public, shared or redistributed use; does not block a localhost demonstration. Nothing is claimed cleared. | Owner or reviewer completes the review and records the outcome, or records that it stays open (IMP-028) |
| OI-04 | MySQL 8.4 LTS not installed (environment prerequisite) | TRD §30.1, §33.6; plan §18.1 | IMP-002, IMP-004 | Closed 2026-12-17 by IMP-004 record (version 8.4.13, packet 64 MiB, STRICT_TRANS_TABLES, bind 127.0.0.1, DB collations as_ci). | None — closed by evidence |
| OI-05 | Provenance of the gazetteer (12 zones, 116 localities); same item as DBO-05 | TRD §33.6; PRD Appendix B; plan §18.1 | IMP-029, IMP-105 | Open (owner decision). Tests use an invented fixture; the shipped locality file is not created until decided. | Owner states the origin, permitted use and attribution of the locality data, and approves the zone codes and locality set |
| TA-03 | Community window, reporter counting and 200-issue cap | TRD §33.2; plan §18.2 | IMP-030, IMP-151 | Provisional, unapproved (TRD §33.2). May be implemented as the TRD describes only if it lives in one named place; never described as approved reference behaviour. | Owner confirms or corrects the assumption (IMP-030) |
| TA-04 | Supporter count per complaint (the representative), not summed across the issue | TRD §33.2; plan §18.2 | IMP-030, IMP-117, IMP-151 | Provisional, unapproved (TRD §33.2). May be implemented as the TRD describes only if it lives in one named place; never described as approved reference behaviour. | Owner confirms or corrects the assumption (IMP-030) |
| TA-05 | Zone centre is the mean of its localities’ coordinates (a technical choice, not reference behaviour) | TRD §33.2; plan §18.2 | IMP-030, IMP-106, IMP-151, IMP-156 | Provisional, unapproved (TRD §33.2). May be implemented as the TRD describes only if it lives in one named place; never described as approved reference behaviour. | Owner confirms or corrects the assumption (IMP-030); cannot be computed until locality data exists (OI-05) |
| TA-17 | After registration, “Use my location” keeps the area only in sessionStorage (cp_area) | TRD §16.4, §33.2 table; APP_FLOW AF-08; DESIGN §20.1; plan §14.17 | IMP-119 | Listed as provisional or unapproved by APP_FLOW AF-08 and DESIGN §20.1; the TRD §33.2 table lists it without that label (see SN-02). Treated as open until the owner states its status. | Owner confirms or corrects the choice and states whether it is provisional (IMP-119) |
| AF-01 | Destination after deleting a complaint is not stated by any approved source (DESIGN label PD) | APP_FLOW §18; plan §18.3 | IMP-031, IMP-126, IMP-128, IMP-129, IMP-178, IMP-186 | Open. Not decided and not assumed; SCR-07 Active tab is only a proposal. The delete action is built, navigation is held in one named place, tests assert no destination. | Owner decides the destination, or approves SCR-07 Active tab |
| AF-02 | Six dashboard tiles have no approved destination | APP_FLOW §18; plan §18.3 | IMP-031, IMP-137, IMP-146 | Open. Tiles drawn static (DA-06); no filter added (EX-09). | Owner confirms static tiles or defines destinations |
| AF-03 | Wizard rules: step movement, ?category= skip, where duplicates appear | APP_FLOW §18; plan §18.3 | IMP-031, IMP-123, IMP-124 | Open. Server validation is authoritative; blocker BLK-05. | Owner decides the step rules |
| AF-04 | Return-to destination after sign-in | APP_FLOW §18; plan §18.3 | IMP-031, IMP-119 | Open. Landing-page behaviour used; no return path (plan default, unconfirmed). | Owner confirms the behaviour |
| AF-05 | Loading-state presentation | APP_FLOW §18; plan §18.3 | IMP-031, IMP-090 | Open. DESIGN recommendation DA-07 in use (unconfirmed). | Owner approves or changes the loading presentation |
| AF-06 | “Services” and “How it works” have no route | APP_FLOW §18; plan §18.3 | IMP-031, IMP-097, IMP-161 | Open. Treated as in-page links on SCR-01; no route added (unconfirmed). | Owner confirms the treatment |
| AF-07 | URL syntax of tab, filters, page numbers, community area and error kinds | APP_FLOW §18; plan §18.3 | IMP-032, IMP-089, IMP-098, IMP-126, IMP-156 | Open. Delegated to the plan as proposals PD-01 and PD-02; blocker BLK-06. | Owner confirms or changes PD-01 and PD-02 (IMP-032) |
| AF-08 | Provisional TA-03 to TA-05, TA-17 and OI-05 affect flows | APP_FLOW §18; plan §18.3 | IMP-029, IMP-030, IMP-151 | Open through those items. | No separate decision; resolved by the items it names |
| AF-10 | Loss of unsaved input after session expiry | APP_FLOW §18; plan §18.3 | None listed | Listed by APP_FLOW; the plan records “No action”. | None required; owner confirms in review |
| AF-11 | Staff navigation offers only “Community map” | APP_FLOW §18; plan §18.3 | IMP-031, IMP-097, IMP-157 | Open. Built as the sources state, unconfirmed. | Owner confirms |
| DO-03 | Home “Report an issue” leads staff to SCR-17 | DESIGN §20.2; plan §18.4 | IMP-033, IMP-161, IMP-187 | Pending decision (PD). Provisional treatment in use. | Owner decides the destination for staff |
| DO-04 | Language and theme preview before Save | DESIGN §20.2; plan §18.4 | IMP-033, IMP-121, IMP-187 | Pending decision (PD). Provisional treatment in use. | Owner decides whether a preview exists (plan default: none) |
| DO-05 | New interface wording not in any source (DESIGN §20.4) | DESIGN §20.2; plan §18.4 | IMP-033, IMP-087, IMP-180, IMP-187 | Pending decision (PD). Provisional treatment in use. | Owner supplies or approves English and Hindi wording |
| DO-06 | Delete confirmation and explanatory panel text | DESIGN §20.2; plan §18.4 | IMP-033, IMP-128, IMP-187 | Pending decision (PD). Provisional treatment in use. | Owner supplies or approves the wording |
| DO-07 | Brand assets and icon library | DESIGN §20.2; plan §18.4 | IMP-033, IMP-090, IMP-187 | Pending decision (PD). Provisional treatment in use. | Owner supplies assets or approves the own SVG icon set |
| DO-08 | Self-hosted Devanagari font | DESIGN §20.2; plan §18.4 | IMP-033, IMP-085, IMP-180, IMP-187 | Pending decision (PD). Provisional treatment in use. | Owner decides (plan default: system fonts only) |
| DO-09 | Utility-bar service name | DESIGN §20.2; plan §18.4 | IMP-033, IMP-097, IMP-187 | Pending decision (PD). Provisional treatment in use. | Owner supplies the name (stand-in: CivicPulse) |
| DA-13 | Touch-target reading (“touch widths” below 1024 px; inline links excluded; no pixel floor) | DESIGN §20.3; plan §18.4 | IMP-033, IMP-099, IMP-187 | Design assumption; approval of DESIGN does not close it. Needs browser verification. | Owner (TRD owner) confirms or corrects; verified in IMP-179 and IMP-187 |
| DA-01 to DA-12 | Other design assumptions (fonts, colour values, sidebar breakpoint, container queries, native controls, static tiles, loading text, no toast or breadcrumbs, marker fills, cluster markers, contrast figures, hover not required) | DESIGN §20.3; plan §18.4 | IMP-179, IMP-187 | Design assumptions with stated risks; unverified (no browser, device or contrast-tool check exists). | Owner reviews at the design review (IMP-187); DA-04 also needs browser verification |
| DBO-01 | A unique collision on complaints.reference has no mapping (retry or 500) | DATABASE_SCHEMA §20; plan §18.5 | IMP-034, IMP-111, IMP-188 | Open. | Owner or TRD owner decides whether to retry with a new value |
| DBO-02 | Content of administration_events.note | DATABASE_SCHEMA §20; plan §18.5 | IMP-034, IMP-133, IMP-188 | Open. | Owner decides what text, if any, is stored |
| DBO-03 | Enum literal conversion technique | DATABASE_SCHEMA §20; plan §18.5 | IMP-025, IMP-027, IMP-034, IMP-065, IMP-188 | Open. | Implementer decides, proved by IMP-025; owner involved only if no conversion gives the required literals |
| DBO-04 | Provider capabilities not verified (descending index, REGEXP_LIKE CHECK, DateOnly, Guid, RESTRICT emission, CHECK on foreign-key columns, collation, LIKE ESCAPE, COUNT(DISTINCT), retry on 1213, sql_mode) | DATABASE_SCHEMA §20; plan §18.5 | IMP-023, IMP-024, IMP-027, IMP-034, IMP-059, IMP-188 | Open. | Implementer at the Day-1 spike; owner involved for any Failed outcome |
| DBO-05 | Zone codes and locality set not final (same item as OI-05) | DATABASE_SCHEMA §20; plan §18.5 | IMP-029, IMP-034, IMP-105, IMP-188 | Open. | See OI-05 |
| DBO-06 | Runtime account has ALL PRIVILEGES on the schema | DATABASE_SCHEMA §20; plan §18.5 | IMP-003, IMP-034, IMP-188 | Open. | Owner or TRD owner decides whether to split migration and runtime accounts |
| DBO-07 | Anonymous REPORTED note has its own English text; the TRD translates system notes by event code alone | DATABASE_SCHEMA §20; plan §18.5 | IMP-034, IMP-087, IMP-114, IMP-188 | Open. | Owner or TRD owner decides how Hindi distinguishes the two variants |
| CF-11 | CHECK constraints on foreign-key columns with ON DELETE RESTRICT (TRD §13.1 versus §13.3) | DATABASE_SCHEMA §3; plan §14.16, §18.5 | IMP-023, IMP-027, IMP-064, IMP-188 | Open. Both constraints kept as the TRD requires; MySQL acceptance not verified. If MySQL rejects either, the fallback is not decided. | No decision unless IMP-023 fails; then the owner decides the fallback |
| PD-01 | Proposal: URL query parameters on existing routes (tab, status, q, categoryId, page, lat, lon, radiusKm) | plan §18.7 (resolves AF-07 in part) | IMP-032, IMP-089, IMP-126, IMP-135, IMP-145, IMP-156 | Proposal by the plan; needs owner confirmation. | Owner confirms or changes (IMP-032) |
| PD-02 | Proposal: valid :kind values of /error/:kind (ten names) | plan §18.7 (resolves AF-07 in part) | IMP-032, IMP-098 | Proposal by the plan; needs owner confirmation. | Owner confirms or changes (IMP-032) |
| PD-03 | Proposal: milestone tags m1 to m6 after Phases 2, 3, 5, 7, 8 and 10 | plan §16.3, §18.7; TRD §29 | None listed | Proposal by the plan; needs owner confirmation. No milestone is established. | Owner confirms or changes the tags; a tag is created only when the owner asks |

**Not listed because closed, decided or defined by a source:** OI-01 (decided, not adopted), OI-03 (closed, PRD v1.1), AF-09 (history only), DO-01 (defined by approved source), DO-02 (noted; the TRD owns the mechanism), and DBD-01 to DBD-16 (the schema’s own recorded choices). Assumptions TA-01, TA-02 and TA-06 to TA-22 other than TA-17 are technical choices of the approved TRD (plan §18.2).

### 8.1 Source notes referred to the owner

Recorded as observed at the initial baseline recorded on 2026-12-14. This tracker does not resolve them, and no source was edited to record them. SN-01 was reconciled later on 2026-12-14 (see its row); the other notes are unchanged.

| Note | Observation | Referred for |
|---|---|---|
| SN-01 | At the initial baseline, DATABASE_SCHEMA.md v1.0 carried the status line "Draft, awaiting review and approval", while the owner had stated that it was approved on 2026-12-13. **Reconciled on 2026-12-14:** the document's own status line and change history now record Approved at documentation and design level (owner approval of 2026-12-13); no schema content, decision or open item was changed. The approval does not verify MySQL, EF Core, Oracle provider, migration or runtime behaviour; OI-04, DBO-01 to DBO-07 and CF-11 stay open. | Reconciled (metadata only). The open items and verification obligations stay referred to the owner |
| SN-02 | APP_FLOW AF-08 and DESIGN §20.1 list TA-17 as provisional, but the TRD §33.2 table lists TA-17 without a provisional label (TA-03 to TA-05 carry it). | Owner or TRD owner: state the status of TA-17 |
| SN-03 | IMP-001 says no implementation task other than environment preparation starts before the plan is approved, but the plan does not list which tasks that covers. | Owner: confirm the tasks that may start before plan approval |
| SN-04 | PRD v1.1 (document list) and APP_FLOW (planned-documents list) still describe IMPLEMENTATION_PLAN.md and TRACKER.md as not yet written. PRD §19 also anticipates implementation tasks and verification methods being mapped in both documents; this tracker links to plan §14 instead of duplicating the mapping. | Owner: update those lists through each document’s own review; confirm the link approach |
| SN-05 | TRD 4.1 pins Microsoft.IdentityModel.JsonWebTokens 8.25.0. Its dependency chain (Microsoft.IdentityModel.Tokens 8.25.0 to Microsoft.Bcl.Cryptography 10.0.2) carries a known high-severity advisory (GHSA-jhxf-6qff-p2jg). With TreatWarningsAsErrors (plan IMP-036, RULES CLN-52) the restore of any project that references it fails with error NU1903 (observed 2026-12-14 in a scratch project; nothing in the repository references the package yet). Bcl.Cryptography has later 10.0.x releases on nuget.org (up to 10.0.16); whether one fixes the advisory was not verified. TRD AR-04 expects vulnerabilities to be reviewed, and no suppression or pin has been added. | Owner or TRD owner, before the first project that references the package (Phase 3 session-token work): choose a pin of the transitive package, a different IdentityModel patch, or a recorded suppression, through a TRD amendment |

## 9. Verification and evidence log

**Completion levels** (plan §16.1). These words are never interchangeable; a higher level is not claimed unless every lower level holds at the same commit.

| Level | Name | Means | Evidence required | Who may declare it |
|---|---|---|---|---|
| 1 | **Documentation complete** | The document or section is written, consistent with its sources and reviewed. Says nothing about code. | The reviewed text and the review note | The author, then the reviewer |
| 2 | **Code complete** | The code or configuration for the task is written and read against its source. It may not compile. | The reviewed change (diff) | The developer |
| 3 | **Build passed** | `scripts/build.ps1` (and `ng build` for front-end work) completes with zero warnings (TRD §27.8 item 1). | The command, the commit, the full output | The developer, with the output recorded |
| 4 | **Tests passed** | The tests named in the task’s Verification column were run and passed (`scripts/test.ps1`; Playwright where named). Skipped or weakened tests do not count. | The command, the commit, the test report | The developer, with the report recorded |
| 5 | **Runtime verified** | The behaviour was observed on the running system: real MySQL, the integrated host, a real browser or the real tool as the task names. | A dated record of what was run and seen (log excerpt, screenshot, query output) | The developer; for items the plan marks as owner-judged, the owner |
| 6 | **Product-owner accepted** | The owner states in writing that the item or phase is accepted. | The owner’s written statement | **Only the product owner** |

**Rules.**

- A structural or document check is not runtime verification. A build is not a test. A test is not owner acceptance.
- Verified needs the task’s own Verification column (plan §8) satisfied at the level its phase requires (plan §16.3), with the evidence recorded here.
- Accepted needs the owner’s explicit written acceptance (Level 6). Only the product owner may declare it.
- Every evidence row names the date, the task, what was done, the command and environment, the actual result, where the evidence is kept and who reviewed it. Do not enter evidence that was not produced.

### 9.1 Evidence log

| Date | Task ID | Verification performed | Command / environment | Result | Evidence location | Reviewer |
|---|---|---|---|---|---|---|
| 2026-12-14 | IMP-001 | Recorded the owner’s decision that the plan is the execution baseline | Owner’s written instruction of 2026-12-14 (chat); plan Section 1 Status line and change log edited | Verified (Level 1): quote of the owner’s authorization recorded in the plan; no open item closed | IMPLEMENTATION_PLAN.md Section 1 and Section 23; this register | Self-review by the AI assistant; not owner-reviewed |
| 2026-12-14 | IMP-002 | Observed the installed server (partial; SELECT VERSION() still owed) | Get-Service MySQL84; mysql.exe --version; mysqld.exe --version; Get-NetTCPConnection -State Listen -LocalPort 3306,33060 (PowerShell 5.1, Windows) | Service Running (Automatic); both binaries report 8.4.13 (MySQL Community Server - GPL); listening only on 127.0.0.1:3306 and 127.0.0.1:33060 | This row; docs/setup/STEP_5_ENVIRONMENT_AUDIT.md | Self-review by the AI assistant; not owner-reviewed |
| 2026-12-14 | IMP-003 | Login to the three schemas as civicpulse_app (partial; SHOW CREATE DATABASE still owed) | Owner-run script with a hidden password prompt; output pasted by the owner | SELECT 1 succeeded on civicpulse, civicpulse_test and civicpulse_e2e; grants listed; each schema had 0 tables | docs/setup/STEP_5_ENVIRONMENT_AUDIT.md section 16 | Self-review by the AI assistant; not owner-reviewed |
| 2026-12-14 | IMP-005 | Toolchain check named in the plan Verification column | dotnet --list-sdks; dotnet --version (in the repository); node -v; npm -v; git --version; dotnet dev-certs https --check --trust (PowerShell 5.1, Windows 11) | SDKs 6.0.428, 9.0.316, 10.0.204, 10.0.403; active 10.0.403; Node v22.23.2; npm 10.9.8; Git 2.53.0.windows.1; trusted development certificate found (CN=localhost, valid 2026-03-13 to 2027-03-13, exit code 0) | This row; IMP-005 register cell | Self-review by the AI assistant; not owner-reviewed |
| 2026-12-14 | IMP-006 | Project exists locally and is excluded from the committed source tree | dotnet new console --framework net10.0; csproj edited to the pinned packages; npx @angular/cli@22.3.1 ng new spike-web --skip-install --skip-git; git status in C:\Projects\CivicPulse | Both projects exist in C:\Projects\CivicPulse-spikes\ (outside the repository); git status lists only the documents and docs/; no restore, build or npm install was run | C:\Projects\CivicPulse-spikes\ (to be deleted after the spikes) | Self-review by the AI assistant; not owner-reviewed |
| 2026-12-14 | IMP-007 | S-16: dotnet restore and npm install with the pinned versions, without overrides | powershell -File C:\Projects\CivicPulse-spikes\run-s16.ps1 (PowerShell 5.1; .NET SDK 10.0.403; Node 22.23.2; npm 10.9.8; sources nuget.org and registry.npmjs.org) | All script checks PASS: restore exit 0, no NU warnings, five NuGet pins and MySql.Data 26.10.0 resolved; npm install exit 0 (419 packages), no ERESOLVE or peer message, npm ls --all exit 0, every pinned package at its pin; one transitive deprecation notice (dts-resolver 3.0.0) | C:\Projects\CivicPulse-spikes\logs\s16-*-20261214-231408.* | Self-review by the AI assistant; not owner-reviewed |
| 2026-12-14 | IMP-014 | S-07: header-only read, 20,000 px rejection and metadata removal, built from fixtures made in code | cd C:\Projects\CivicPulse-spikes\CivicPulse.Spikes; dotnet build -c Release (0 warnings); dotnet run -c Release --no-build -- s07 (SkiaSharp 4.159.0, .NET 10.0.15, Windows 11) | 30 checks: 25 passed, 5 failed. Header read, 20,000 px rejection and 6 boundary cases passed; metadata check failed only for variant A (APP2 in JPEG, iCCP in PNG written by the encoder); variant B passed all 4 fixtures; variant C failed for JPEG. Observations: header read 0.01 ms and 0.0 to 0.1 MiB, full decode 29 to 54 ms and about 45 MiB | C:\Projects\CivicPulse-spikes\logs\s07-*.txt (two runs; the second adds variant C and colour-space diagnostics) | Self-review by the AI assistant; not owner-reviewed |
| 2026-12-14 | IMP-016 | S-09: CSP in integrated mode with the TRD 11.5 header and nonce design, Angular 22 zoneless, Transloco, Leaflet and markercluster, checked by HTTP calls and a real Chrome | dotnet build -c Release for CivicPulse.Spikes.Web; ng build (production, and a variant with inlineCritical=false); node s09.mjs (Playwright 1.66.0, installed Chrome, headless, temporary profile; host on https://localhost:7080 with the trusted dev certificate; OpenStreetMap tiles over the network) | 83 checks: 77 passed, 6 failed. Nonce equality, difference, caching headers, 404 rules, cookie allow-list, start-up refusal of malformed templates, map, clusters, icons, language switch and deep link passed. Failed: exactly-once token rule against real Angular output (6 or 3 occurrences); Leaflet data: GIF reported as CSP violations (85 to 87 events per run). With the TileLayer patch: no violation, no CSP console message in either build. Ports 7080 and 5080 are free again; ports 4200 and 4201 were not touched | C:\Projects\CivicPulse-spikes\logs\s09-20261215-002029.txt (earlier s09-* logs are development runs) | Self-review by the AI assistant; not owner-reviewed |
| 2026-12-14 | IMP-036 | Plan Verification column: dotnet --version in the repository; dotnet tool restore; git check-ignore. Extra: the root files copied to a scratch project (C:\Projects\CivicPulse-spikes\verify-imp036) with all 13 pinned packages, one clean file and one negative file per rule | dotnet --version; dotnet tool restore; dotnet ef --version; git check-ignore -v (secrets.json, .env, .env.local, dist, .angular, node_modules, bin, obj, API wwwroot, test-results, civicpulse-*.sql, *.pem) and the reverse check for the new root files; dotnet build and dotnet format --verify-no-changes in the scratch project (SDK 10.0.403, PowerShell 5.1, Windows 11) | dotnet --version 10.0.403; dotnet-ef 10.0.16 restored and reported; every secret and build pattern ignored, no new root file ignored. Scratch build: restore of the 12 packages other than JsonWebTokens succeeded and the clean file built with 0 warnings and 0 errors; IDE1006 (private field, interface), IDE0051, IDE0005, CA1502 (complexity 17) and EF1002 each failed the build; dotnet format passed on an LF file and reported ENDOFLINE on a CRLF file. Restore with JsonWebTokens 8.25.0 failed with NU1903 (SN-05) | This row; scratch project verify-imp036 (to be deleted with the spikes) | Self-review by the AI assistant; not owner-reviewed |
| 2026-12-14 | IMP-037 | Plan Verification column: dotnet build backend with warnings as errors; extra: reference graph read back and project and package counts | dotnet build backend/CivicPulse.slnx --no-incremental -warnaserror; dotnet format backend/CivicPulse.slnx --verify-no-changes; dotnet list <project> reference for each project (SDK 10.0.403, PowerShell 5.1, Windows 11) | Build succeeded, 0 warnings, 0 errors, all six projects built; format check exit 0; reference lists equal the TRD 6.2 table; 0 PackageReference elements; git status shows only source files (bin and obj ignored) | This row; backend/ | Self-review by the AI assistant; not owner-reviewed |
| 2026-12-14 | IMP-038 | Plan Verification column: the tests pass on the empty solution; each fails when a forbidden reference is added (shown once and reverted) | dotnet test --project backend/tests/CivicPulse.UnitTests (xunit v3 on Microsoft.Testing.Platform; SDK 10.0.403, PowerShell 5.1, Windows 11); temporary violations written and reverted by a script; dotnet build -warnaserror --no-incremental; dotnet format --verify-no-changes | Baseline: 11 passed, 0 failed. Temporary violations, each failing exactly the named test and listing the offender: SkiaSharp in Domain; MySql.EntityFrameworkCore in Application; a controller file naming CivicPulseDbContext; DateTime.UtcNow in Domain; DateTimeOffset.Now in Infrastructure; FingerprintKey in an Api file; Microsoft.AspNetCore.App framework reference in Application; a tightened layer table (Api to Domain). A comment that mentions DateTime.UtcNow did not fail (as intended). After revert: 11 passed, build 0 warnings, format exit 0. A circular project reference is rejected by the compiler (MSB4006) before the tests run, so every upward reference is caught by the build itself | This row; backend/tests/CivicPulse.UnitTests/Architecture | Self-review by the AI assistant; not owner-reviewed |
| 2026-12-15 | IMP-039 | Plan Verification column: unit tests for each limit against the PRD values; enum literal list equals DB 14.4 | dotnet test --project backend/tests/CivicPulse.UnitTests; dotnet build backend/CivicPulse.slnx -warnaserror; dotnet format --verify-no-changes (SDK 10.0.403, PowerShell 5.1, Windows 11) | 44 tests passed (11 architecture + 33 Domain: 11 Limits, 18 enum literal, 4 exception); build 0 warnings; format exit 0 | This row; backend/src/CivicPulse.Domain; backend/tests/CivicPulse.UnitTests/Domain | Self-review by the AI assistant; not owner-reviewed |
| 2026-12-16 | IMP-040 | Plan Verification column: every code has English text and an error class; the set equals the TRD 8.4 catalogue | dotnet test --project backend/tests/CivicPulse.UnitTests; dotnet build backend/CivicPulse.slnx -warnaserror; dotnet format --verify-no-changes (SDK 10.0.403, PowerShell 5.1, Windows 11) | 55 tests passed (previous 44 + 7 ErrorCodes + 4 MessageCatalogue); build 0 warnings; format exit 0 | This row; ErrorClass.cs, ErrorEntry.cs, ErrorCodes.cs, MessageCatalogue.cs; Domain tests | Self-review by the AI assistant; not owner-reviewed |
| 2026-12-16 | IMP-041 | Plan Verification: 1/2/4/5 reporters; each status; before/at/after due; 0 hours→1; 149/150/151 and 249/250/251 m; wrap-around box | dotnet test --project backend/tests/CivicPulse.UnitTests; dotnet build backend/CivicPulse.slnx -warnaserror; dotnet format --verify-no-changes | 92 tests passed; build 0 warnings; format exit 0 | PriorityCalculator, ProgressPercent, SlaCalculator, GeoDistance + unit tests | Self-review by the AI assistant; not owner-reviewed |
| 2026-12-16 | IMP-042 | Plan Verification: 4/5/1000/1001 chars; whitespace; Devanagari; supplementary-plane as two; 41-char ref rejected; hostile LIKE and CSV | dotnet test --project backend/tests/CivicPulse.UnitTests; dotnet build backend/CivicPulse.slnx -warnaserror; dotnet format --verify-no-changes | 131 tests passed; build 0 warnings; format exit 0 | NoteRules, ReferenceNumber, IRandomSource (+ crypto/fake), LikePattern, CsvCell + unit tests | Self-review by the AI assistant; not owner-reviewed |
| 2026-12-16 | IMP-043..046 | Host starts; no secret in git; options validator; exception→problem details; health 200 UP; both test projects run | dotnet test backend/CivicPulse.slnx; dotnet build -warnaserror; format --verify-no-changes | 144 tests passed (unit + integration); build 0 warnings; format exit 0 | Api Program/Options/Middleware/Handler/Health; IntegrationTests factory + health/correlation; UnitTests options/handler | Self-review by the AI assistant; not owner-reviewed |
| 2026-12-17 | IMP-047 | ng build; ng test; npm run lint; prettier --check on empty workspace | npx ng build; npx ng test; npm run lint; npm run format:check (Node 22.23.2, npm 10.9.8, PowerShell 5.1) | Production build exit 0 under budgets; 4 frontend tests passed; eslint exit 0; prettier exit 0. typescript-eslint raised to 8.76.0 for ESLint 10 FlatESLint compatibility; [innerHTML] banned via BoundAttribute (no-inner-html rule absent in angular-eslint 22.8) | frontend/ | Self-review by the AI assistant; not owner-reviewed |
| 2026-12-17 | IMP-048 | Both scripts exit 0 with zero warnings | powershell -File scripts/build.ps1; powershell -File scripts/test.ps1 | build.ps1: SPA copied to wwwroot with __CP_* tokens, Release build 0 warnings. test.ps1: 145 backend tests + 4 frontend tests + lint + prettier + format exit 0 | scripts/build.ps1; scripts/test.ps1 | Self-review by the AI assistant; not owner-reviewed |
| 2026-12-17 | IMP-049 | Snapshot match both sides; changed snapshot fails consumer once | dotnet test (golden health); ng test; temporary health.get.json status DOWN then restore | Integration golden assert passed; frontend fixture passed; DOWN mutation failed 2 frontend assertions (restored, green again) | contracts/golden; GoldenJson.cs; frontend testing/golden.ts | Self-review by the AI assistant; not owner-reviewed |
| 2026-12-17 | IMP-050 | Each kept README step executed or marked Pending | Executed: tool restore path, npm install/ci path, build.ps1, test.ps1, health via integration tests. Pending left marked: assistant MySQL SHOW/SELECT, full user-secrets walk-through, demo sign-in | README steps match what was run; Pending steps remain labelled | README.md | Self-review by the AI assistant; not owner-reviewed |
| 2026-12-17 | IMP-002 | SELECT VERSION() as civicpulse_app | mysql --login-path=civicpulse_app -e "SELECT VERSION()" (after owner setup-local-credentials.ps1) | 8.4.13 | C:\Projects\CivicPulse-spikes\logs\mysql-imp002-004-20261217-103225.txt | Self-review by the AI assistant; not owner-reviewed |
| 2026-12-17 | IMP-003 | SHOW CREATE DATABASE for three schemas; SHOW GRANTS | same login-path evidence script | All three: utf8mb4 / utf8mb4_0900_as_ci; ALL PRIVILEGES on those schemas only | same log | Self-review by the AI assistant; not owner-reviewed |
| 2026-12-17 | IMP-004 | Server settings + bind_address for OI-04 | same login-path evidence script + SHOW VARIABLES bind_address | packet 67108864; STRICT_TRANS_TABLES present; isolation REPEATABLE-READ (default); lock wait 50; redo 104857600; bind 127.0.0.1; port 3306 | same log; OI-04 and BLK-01 closed | Self-review by the AI assistant; not owner-reviewed |
| 2026-12-17 | IMP-051 | Plan Verification: integration test opens CivicPulseDbContext against civicpulse_test; session +00:00 and utf8mb4 forced | dotnet build backend/CivicPulse.slnx -warnaserror; dotnet test backend/CivicPulse.slnx; dotnet format --verify-no-changes (SDK 10.0.403, PowerShell 5.1, Windows 11; MySQL 8.4.13 civicpulse_test via user-secrets) | Build 0 warnings; 146 tests passed (145 prior + 1 DbContext connectivity); format exit 0; test asserted @@session.time_zone=+00:00, @@character_set_connection=utf8mb4, DATABASE()=civicpulse_test | This row; Infrastructure/Persistence; IntegrationTests/Persistence | Self-review by the AI assistant; not owner-reviewed |

### 9.2 Document checks (not task evidence)

These documentation checks do not change any task status and are not evidence for any task.

| Date | Subject | Check | Result | Level |
|---|---|---|---|---|
| 2026-12-14 | IMPLEMENTATION_PLAN.md | Scripted structural validation of the plan document (IDs, counts, dependencies, section consistency) | Passed; reported with the plan | Level 1 (documentation) only |

### 9.3 Verification still owed by the sources

| Obligation | Source | Status | Tasks |
|---|---|---|---|
| Spikes S-01 to S-16 | TRD §33.5 | All executed: S-07 Failed+S07-B; others Passed (S-09 after disposition re-run; S-15 HttpClient core, browser dual-mode OBS) | IMP-008 to IMP-022 |
| Four database probes | DATABASE_SCHEMA; plan §6.3 | All four executed 2026-12-17 (Passed; IMP-025 notes DBO-03 member-name storage) | IMP-023 to IMP-026 |
| MySQL verification record (OI-04) | TRD §33.6; plan IMP-004 | Not recorded | IMP-004 |
| Database validation VC-01 to VC-45 | DATABASE_SCHEMA | All unticked | IMP-059, IMP-188 |
| DESIGN browser, device, contrast and accessibility checks | DESIGN §20.5, §21 | Never performed | IMP-179, IMP-187 |
| APP_FLOW verification | APP_FLOW | Not performed | IMP-186 |

## 10. Phase gate and milestone record

Entry conditions, exit criteria and required levels are copied from [IMPLEMENTATION_PLAN.md](IMPLEMENTATION_PLAN.md) §7 and §16.3 and are not changed here. A phase is finished only when **all** of its exit criteria are met at the stated level and the owner has recorded the exit decision. A task of a later phase may start as soon as its own dependencies are Verified; the phase itself is not finished until its exit criteria are.

### 10.1 Phase 0 governance (plan §16.5)

Phase 0 has 20 checks: 16 spikes (S-01 to S-16, IMP-007 to IMP-022) and 4 database probes (IMP-023 to IMP-026). The MySQL verification record (IMP-004, OI-04) is a separate record and is not a 21st check. IMP-027 is the gate record.

| Idea | Meaning |
|---|---|
| Execution | The check was actually run, against MySQL, the toolchain or a browser as the check names it. A check that was not executed has no result. |
| Outcome | Exactly one of **Passed** (executed and the pass criterion of TRD §33.5 or DATABASE_SCHEMA is met, with evidence), **Failed** (executed and the criterion is not met, with evidence) or **Not run** (not executed, with the reason). A missing outcome counts as Not run. |
| Disposition | What is done about a Failed outcome: the fallback that the approved source documents, applied exactly as the source specifies (for example the gazetteer fallback for an unreachable Photon host, TRD §33.5 S-10 and TD-24), or an owner decision recorded as **unresolved** where the source leaves the fallback to the owner (TRD §33.5, TR-01; DATABASE_SCHEMA CF-11 says the fallback is not decided). This plan makes none of these decisions. A Not run outcome has no disposition other than to be executed. |
| Gate record (IMP-027) | **Complete** when all 20 checks (S-01 to S-16 and the four probes) each have an outcome, and the MySQL verification record IMP-004 exists. It is complete even when some outcomes are Failed or Not run. A complete record is **not** a passed gate: it passes as “all Passed” only if all 20 Passed. |
| Phase 0 exit | Eligible only when **all** of these hold: the gate record is complete and the owner has reviewed it; **every one of the 20 checks was actually executed** and its result is documented (no outcome is Not run); every Failed outcome is still shown as Failed and has its disposition recorded (the documented fallback applied as specified, or an unresolved owner decision); and the tasks that rely on each Failed item are listed and stay Blocked or Conditional. It does **not** require every check to Pass. |

- A Not run check is never recorded as Passed and is never counted as runtime verified (Level 5). If a check cannot be executed, Phase 0 stays open: the approved sources define no exception, and this plan does not define one.
- A Failed outcome is never relabelled Passed to close the phase.
- IMP-027 reaches Verified when its record is complete and reviewed. That does not close Phase 0. Its own dependencies are satisfied by a recorded outcome, whereas a later task may start only when its dependencies are Verified and it does not rely on a Failed or Not run item.
- A check task is Verified only if its check was executed and Passed with evidence; a Failed check is shown as Blocked with the blocker named; a Not run check stays in its earlier state.

Also: Gate record completeness and Phase 0 exit are different things. A complete record does not mean the gate passed. A Not run check is never runtime verified. A Failed check stays Failed and needs the source-defined fallback or an unresolved owner decision. Phase 0 exit does not require every check to pass; it requires every check to have been executed and documented, the record to be complete and owner-reviewed, and every Failed outcome to have its disposition recorded. Tasks that rely on an unresolved failure stay Blocked or Conditional. No exception mechanism exists.

### 10.2 Gate record for the 20 checks and the MySQL record

| Task ID | Check | Outcome (Passed / Failed / Not run) | Evidence |
|---|---|---|---|
| IMP-004 | MySQL verification record (OI-04), separate from the 20 checks | Passed | Verified 2026-12-17 with owner login-path credentials; log C:\Projects\CivicPulse-spikes\logs\mysql-imp002-004-20261217-103225.txt; OI-04/BLK-01 closed. |
| IMP-007 | Run spike S-16: pinned package install check | Passed | See the IMP-007 register cell and section 9.1 (2026-12-14) |
| IMP-008 | Run spike S-01: migration, CHECK constraints and collation with the Oracle provider | Passed | 2026-12-17: CreateTables DDL path with MySql.EntityFrameworkCore 10.0.12; CHECK CK_spike_s01_score enforced; table collation utf8mb4_0900_as_ci; second CreateTables fails safely. Log C:\Projects\CivicPulse-spikes\logs\s01-20261217-105137.txt. Note: used CreateTables (not Migrate history); Migrate+HasData covered by S-03. |
| IMP-009 | Run spike S-02: row locks, lock-timeout and deadlock error numbers | Passed | 2026-12-17: FOR UPDATE serialize; FOR SHARE; 1205; 1213 + ChangeTracker.Clear retry. Log C:\Projects\CivicPulse-spikes\logs\s02-*.txt. |
| IMP-010 | Run spike S-03: HasData seed of 9 departments and 16 categories | Passed | 2026-12-17: migration seeds 9+16; second migrate no dup. Log C:\Projects\CivicPulse-spikes\logs\s03-*.txt. |
| IMP-011 | Run spike S-04: Devanagari text under utf8mb4_0900_as_ci | Passed | 2026-12-17: Devanagari round-trip; case-insensitive Latin search. Log C:\Projects\CivicPulse-spikes\logs\s04-*.txt. |
| IMP-012 | Run spike S-05: EF.Functions.Like with escape character ! | Passed | 2026-12-17: %, _, ! literal; case-insensitive. Log C:\Projects\CivicPulse-spikes\logs\s05-*.txt. |
| IMP-013 | Run spike S-06: LONGBLOB round-trip of 6 MiB | Passed | 2026-12-17: 6 MiB byte-identical. Log C:\Projects\CivicPulse-spikes\logs\s06-*.txt. |
| IMP-014 | Run spike S-07: SkiaSharp header-only dimensions and metadata removal | Failed | Checks 1 and 2 passed; check 3 failed for the plain re-encode (colour profile written by the encoder); the untagged-surface variant passed. See the IMP-014 register cell, section 9.1 and BLK-11. **Disposition 2026-12-17: S07-B (Variant B). Outcome remains Failed — not relabelled Passed.** |
| IMP-015 | Run spike S-08: SkiaSharp edge cases | Passed | 2026-12-17 under S07-B Variant B: EXIF 1–8 upright; truncated refused; APNG rejected; zero-size refused. Log C:\Projects\CivicPulse-spikes\logs\s08-*.txt. S-07 remains Failed. |
| IMP-016 | Run spike S-09: CSP with Angular 22, Leaflet, markercluster and Transloco in integrated mode | Passed | First run 2026-12-14 Failed (77/83). Disposition 2026-12-17: S09-NONCE-MULTI; S09-LEAFLET-DEP-PATCH; S09-MC-ESM (original Failed not erased). Re-run 2026-12-17 **Passed** 79/79 (log C:\Projects\CivicPulse-spikes\logs\s09-20261217-104849.txt): nonce-multi host starts on real Angular builds; LANG/THEME exactly-once; unresolved __CP_* refused; replace-all same per-response nonce; Leaflet emptyImageUrl dep-patched to /assets/leaflet-empty.gif in leaflet.js + leaflet-src.js + leaflet-src.esm.js; img-src has no data:; zero CSP violations both builds; MarkerClusterGroup ESM. TRD amendments drafted, not applied (BLK-12 open until TRD apply). |
| IMP-017 | Run spike S-10: Photon request and fallback | Passed | 2026-12-17: Photon Jaipur in ~1s; unreachable 127.0.0.1:9 falls back to gazetteer. Log C:\Projects\CivicPulse-spikes\logs\s10-*.txt. |
| IMP-018 | Run spike S-11: duplicate-key error number | Passed | 2026-12-17: MySQL 1062 on duplicate PK. Log C:\Projects\CivicPulse-spikes\logs\s11-*.txt. |
| IMP-019 | Run spike S-12: DATETIME(6) as UTC | Passed | 2026-12-17: ticks round-trip; Kind observed (treat as UTC). Log C:\Projects\CivicPulse-spikes\logs\s12-*.txt. |
| IMP-020 | Run spike S-13: GroupBy with COUNT(DISTINCT) and paged Skip/Take | Passed | 2026-12-17: server-side SQL via ToQueryString + Skip/Take. Log C:\Projects\CivicPulse-spikes\logs\s13-*.txt. |
| IMP-021 | Run spike S-14: Respawn between tests | Passed | 2026-12-17: Respawn cleared temp rows; kept spike_departments/categories. Log C:\Projects\CivicPulse-spikes\logs\s14-*.txt. |
| IMP-022 | Run spike S-15: cookies and antiforgery in both run modes | Passed | 2026-12-17 HttpClient harness: cp_af/XSRF-TOKEN/cp_session/cp_lang/cp_theme attributes; 401/403 CSRF_INVALID; token rotation; logout CSRF guard. OBS: browser dual-mode (ng serve + cookie overwrite) not automated — see log. C:\Projects\CivicPulse-spikes\logs\s15-*.txt. |
| IMP-023 | Probe MySQL acceptance of the two CHECK constraints on foreign-key columns | Passed | 2026-12-17: CK on FK columns accepted. Log C:\Projects\CivicPulse-spikes\logs\p023-*.txt. |
| IMP-024 | Probe provider emission of schema features DATABASE_SCHEMA flags as unverified | Passed | 2026-12-17: DESC index, REGEXP_LIKE CHECK, Guid/date OK. Log C:\Projects\CivicPulse-spikes\logs\p024-*.txt. |
| IMP-025 | Probe enum literal conversion (DBO-03) | Passed | 2026-12-17: default EF stores member names (InProgress/Hi); production needs explicit upper-case conversion (DBO-03 observation). Log C:\Projects\CivicPulse-spikes\logs\p025-*.txt. |
| IMP-026 | Probe the worst-case photograph write | Passed | 2026-12-17: 20 MiB LONGBLOB round-trip OK. Log C:\Projects\CivicPulse-spikes\logs\p026-*.txt. |

At the initial baseline recorded on 2026-12-14, every check had the outcome “Not run” because no check had been executed. The Outcome and Evidence columns above are the current record. Update a row only with a real outcome and the evidence reference. Disposition of any Failed outcome is recorded in the Evidence column or section 8 (documented fallback, or unresolved owner decision).

### 10.3 Phase records

At the initial baseline recorded on 2026-12-14, for every phase below the gate evidence was none, the owner review had not been performed, no exit decision had been made and no milestone was established (tag proposals under PD-03 are unconfirmed). This describes the initial baseline only. The Gate evidence, Owner review, Exit decision and Milestone rows in each phase table below are the current record; they are updated under section 12 as evidence is recorded and as the owner reviews and decides.

#### Phase 0 — Prerequisites and technical verification

| Item | Record |
|---|---|
| Entry conditions | This plan has been reviewed by the product owner (IMPLEMENTATION_PLAN status moves from Draft to Approved by the owner, not by this document). Met on 2026-12-14: the owner’s instruction authorizing the plan as the execution baseline (IMP-001 evidence, 9.1). |
| Required level at exit | Level 5, runtime verified, for each of the 20 checks (each must have been actually executed against MySQL, the toolchain or a browser, and its result documented). A Not run check is not runtime verified. If a check cannot be executed, Phase 0 stays open: the approved sources define no exception and this plan defines none. Documentation only is not enough for this phase. See plan §16.5. |
| Tasks whose verification closes the phase | IMP-004, IMP-007, IMP-008, IMP-009, IMP-010, IMP-011, IMP-012, IMP-013, IMP-014, IMP-015, IMP-016, IMP-017, IMP-018, IMP-019, IMP-020, IMP-021, IMP-022, IMP-023, IMP-024, IMP-025, IMP-026, IMP-027 |
| Gate evidence | None |
| Owner review | Not performed |
| Exit decision | Not decided |
| Milestone | None proposed |

Exit criteria:

1. MySQL 8.4 LTS is installed and verified (server version, max_allowed_packet of at least 64 MiB, the three schemas, the least-privilege account) and the result is recorded (OI-04 is closed only by that record).
2. Each of S-01 to S-16 has been actually executed and its outcome documented as Passed or Failed with the evidence. A spike recorded as Not run keeps Phase 0 open: a Not run check is never runtime verified.
3. The four database probes (CHECK on foreign-key columns, provider emission of flagged schema features, enum literal conversion, worst-case photograph write) have each been actually executed and their outcome documented as Passed or Failed with the evidence. A probe recorded as Not run keeps Phase 0 open.
4. Gate record: the Phase 0 gate task depends on all 20 checks (S-01 to S-16, the four probes) and on the MySQL verification record, and lists each item individually as Passed, Failed or Not run (a missing outcome counts as Not run). The record is complete when every item has an outcome, even if some are Failed or Not run; a complete record is not a passed gate and does not by itself close Phase 0. It is never recorded as passed because a subset passed.
5. Failed outcomes: every Failed outcome stays Failed (it is never relabelled Passed to close the phase) and has its disposition recorded: the fallback that the approved source documents, applied exactly as the source specifies, or an owner decision recorded as unresolved (the plan makes none of these decisions). The later tasks that rely on a Failed item are listed and stay Blocked or Conditional. Phase 0 does not require every check to pass; it requires every check to have been executed and every Failed outcome to have its disposition recorded.
6. The Phase 0 gate task records which Phase 1 to 10 tasks are unblocked, which stay Conditional or Blocked, and which need an owner decision, and the owner has reviewed the record.

Open items that affect this phase: OI-04 (MySQL), OI-02, OI-05, TA-03 to TA-05, AF-01 to AF-11, DO-05 to DO-09, DA-13, DBO-01 to DBO-07, PD-01 and PD-02 (proposals of this plan).

#### Phase 1 — Foundation

| Item | Record |
|---|---|
| Entry conditions | Phase 0 gate record complete (IMP-027; a complete record is not a Phase 0 exit, plan §16.5); the toolchain task is verified; the Phase 0 spike S-16 (package install) has passed or the owner has decided the alternative. **Owner deviation of 2026-12-14 (plan section 7.3):** IMP-036 to IMP-050 may start before IMP-027 is complete; the gate record is not complete and the condition above is not met. IMP-051 and later tasks keep their dependency on IMP-027. |
| Required level at exit | Level 4, tests passed, with Level 3 (build passed) for the scripts; no runtime claim beyond the health endpoint. |
| Tasks whose verification closes the phase | IMP-038, IMP-048 |
| Gate evidence | None |
| Owner review | Not performed |
| Exit decision | Not decided |
| Milestone | None proposed |

Exit criteria:

1. scripts/build.ps1 completes with zero warnings on the empty feature set and scripts/test.ps1 runs the (still small) unit, architecture, frontend and lint suites green.
2. The architecture tests of TRD §27.3 pass (Domain without package references; Application referencing only Microsoft.EntityFrameworkCore; controllers not referencing the DbContext).
3. API-01 answers 200 without touching the database; the correlation id, problem-details mapping and JSON conventions are covered by tests.
4. The Angular workspace builds and its test runner and lint run.

Open items that affect this phase: TD-02 (TypeScript pin) and TD-04 depend on spike S-16 and S-01 results.

#### Phase 2 — Database and persistence

| Item | Record |
|---|---|
| Entry conditions | Phase 1 exit; MySQL verified (Phase 0); the Phase 0 provider spikes S-01 to S-06 and S-11 to S-14 and the four database probes have been executed and their outcomes recorded (a Failed or Not run outcome keeps the tasks that rely on it Blocked or Conditional, plan §16.5); the owner has been asked for DBO-01, DBO-02, DBO-06 and DBO-07 (the plan does not decide them). |
| Required level at exit | Level 5, runtime verified against a real MySQL 8.4 schema; documentation or an in-memory provider is not accepted (TD-32). |
| Tasks whose verification closes the phase | IMP-061, IMP-064, IMP-065, IMP-066 |
| Gate evidence | None |
| Owner review | Not performed |
| Exit decision | Not decided |
| Milestone | m1 (proposed, unconfirmed): persistence layer verified. Status: not established. |

Exit criteria:

1. The initial migration was generated, read line by line and contains no ON DELETE CASCADE (VC-10); it applies to an empty schema, a second start is a no-op and a later migration applies to a schema that already holds rows (VC-08, VC-09).
2. Every table, column, index and foreign key matches DATABASE_SCHEMA.md §8, §9 and §11 (VC-01 to VC-07) or each difference is recorded as an open item for the owner.
3. All 30 CHECK constraints are proved by direct SQL violation tests, unless the provider or MySQL cannot create one, in which case the fallback is brought to the owner as a decision (CF-11, DBO-04).
4. Round-trip tests pass for enum literals, booleans, DATETIME(6), blobs, collation and LIKE escaping (VC-12 to VC-17).

Open items that affect this phase: DBO-01 (reference collision), DBO-02 (administration note), DBO-03 (enum conversion technique), DBO-04 (provider capabilities), DBO-06 (runtime account rights), DBO-07 (REPORTED note translation), CF-11.

#### Phase 3 — Authentication, sessions and security

| Item | Record |
|---|---|
| Entry conditions | Phase 2 exit (users and login_sessions exist and are verified); spikes S-09, S-13 and S-15 executed and their outcomes recorded, for the parts that depend on them (a Failed or Not run outcome keeps those parts Blocked or Conditional, plan §16.5). |
| Required level at exit | Level 4 (tests passed) for the server rules; Level 5 (runtime verified in a browser) for the nonce and CSP behaviour, which is part of spike S-09 and of the Phase 9 integrated checks. |
| Tasks whose verification closes the phase | IMP-084 |
| Gate evidence | None |
| Owner review | Not performed |
| Exit decision | Not decided |
| Milestone | m2 (proposed, unconfirmed): secure session foundation verified. Status: not established. |

Exit criteria:

1. Sign-in, sign-out, registration, session bootstrap and preferences work through the HTTP API in the in-process test host with real MySQL; tampered, expired, revoked and disabled-user cookies are refused (EC-03 to EC-06).
2. Every cookie attribute of TRD §11.1 is asserted; CSRF refusal order (401, 403 ROLE_NOT_ALLOWED, 403 CSRF_INVALID) is tested for every unsafe endpoint other than API-05, and API-05 is tested on its own.
3. The host refuses to start for every bad-configuration case of TRD §12.3, §10.5 and §24.2 with a message that names the setting and leaks no value.
4. The SPA entry page carries one nonce per response in header and body, is never cached and the unsubstituted template is never served.

Open items that affect this phase: TR-05 (CSP against Leaflet and Angular), TR-19 (sign-in timing, accepted), AR-01 not adopted, TD-40 retained.

#### Phase 4 — Shared frontend foundation and design system

| Item | Record |
|---|---|
| Entry conditions | Phase 1 exit (workspace) and the Phase 3 session endpoints (API-02 to API-06) available; the owner has been asked for the wording and brand items DO-05 to DO-09 (placeholders may be used and are marked provisional). |
| Required level at exit | Level 4, tests passed. Visual correctness (colours, spacing) is not claimed at this level; it is a Phase 9 and Phase 10 review (DA-02, DA-04, DA-11, DA-13). |
| Tasks whose verification closes the phase | IMP-099, IMP-100, IMP-101 |
| Gate evidence | None |
| Owner review | Not performed |
| Exit decision | Not decided |
| Milestone | None proposed |

Exit criteria:

1. Every component of the shared set has component tests that assert the text label (not only colour), the keyboard operation and the focus ring.
2. The translation-parity test passes: every English key has a Hindi value, and every error code has English and Hindi entries.
3. The router matches the 18 rows of TRD §7.2; guards redirect as TRD §7.2 states; wrong-role navigation shows the SCR-17 page.
4. No breadcrumb, toast or skeleton component exists (C-20, C-23, C-26).

Open items that affect this phase: AF-05 (loading presentation), AF-06 and AF-11 (navigation items), AF-07 and PD-01 and PD-02 (URL syntax and error-kind names), DO-05 to DO-09, DA-02 to DA-04, DA-11, DA-13.

#### Phase 5 — Core citizen workflows

| Item | Record |
|---|---|
| Entry conditions | Phase 3 exit and Phase 4 exit; spikes S-06 to S-08 and S-10 have been executed and their outcomes recorded (plan §16.5); the AF-03 owner decision is available before wizard step navigation is built (otherwise only the baseline of DESIGN §14.6 is built and the open point stays open). |
| Required level at exit | Level 4 for the endpoints; Level 5 for the citizen journeys in a browser. |
| Tasks whose verification closes the phase | IMP-129 |
| Gate evidence | None |
| Owner review | Not performed |
| Exit decision | Not decided |
| Milestone | m3 (proposed, unconfirmed): citizen path verified. Status: not established. |

Exit criteria:

1. API-07 to API-20, API-23, API-24, API-30 to API-33, API-37 and API-11 and API-12 pass their integration tests, including every failure scenario of T-01 and T-08 to T-11 in the prescribed check order.
2. A fault injected after each write step of submit leaves no complaint, evidence or event (VC-18).
3. Citizen journeys CJ-01 to CJ-06 pass in Playwright in English and Hindi against the integrated host. The screen shown immediately after a delete is not asserted while AF-01 is open; the delete outcome itself is.
4. Uploads: the limit and one byte over, a disguised file and EXIF removal end to end pass.

Open items that affect this phase: AF-01, AF-03, AF-04, AF-07, AF-08, OI-05 (real gazetteer), TA-04, TA-05, DBO-01, DBO-07, DO-06.

#### Phase 6 — Administrator workflows

| Item | Record |
|---|---|
| Entry conditions | Phase 5 exit (the shared state machine, lists and detail exist). |
| Required level at exit | Level 4 for the endpoints and race tests; Level 5 for the administrator journeys in a browser. |
| Tasks whose verification closes the phase | IMP-140 |
| Gate evidence | None |
| Owner review | Not performed |
| Exit decision | Not decided |
| Milestone | None proposed |

Exit criteria:

1. API-22, API-25, API-26, API-39 and API-42 to API-45 pass their integration tests including every failure scenario of T-02 to T-04.
2. Assignment races (two administrators; assign versus disable) never leave a disabled officer with new work (VC-21).
3. Administrator journeys AJ-01 to AJ-05 pass in Playwright in English and Hindi.
4. Administration events are written for officer create, enable and disable and exposed nowhere (KL-12).

Open items that affect this phase: AF-02 (six dashboard tiles without a destination), CF-01 (assignment note), DBO-02 (administration event note).

#### Phase 7 — Officer workflows

| Item | Record |
|---|---|
| Entry conditions | Phase 6 exit (assignment exists); the image pipeline from Phase 5 is verified. |
| Required level at exit | Level 4 for the endpoints; Level 5 for the lifecycle journeys in a browser. |
| Tasks whose verification closes the phase | IMP-149, IMP-150 |
| Gate evidence | None |
| Owner review | Not performed |
| Exit decision | Not decided |
| Milestone | m4 (proposed, unconfirmed): full complaint lifecycle verified. Status: not established. |

Exit criteria:

1. API-21, API-27, API-28, API-29 and API-40 pass their integration tests including every failure scenario of T-05 to T-07.
2. A rejected photograph or a fault after the evidence insert leaves no evidence, status or event (VC-26).
3. The full lifecycle (report, assign, start, update, resolve, confirm; reject; reopen and resolve again) passes through the real HTTP API and in the browser (SC-P-02 and the lifecycle part of SC-P-03).
4. The officer never sees the reporter identity of an anonymous complaint.

Open items that affect this phase: AF-02 (two officer tiles), TA-21 (animated PNG handling), DEV-01.

#### Phase 8 — Community, maps and supporting views

| Item | Record |
|---|---|
| Entry conditions | Phase 5 exit (support endpoint, map wrapper, lists); the owner has been asked to confirm TA-03, TA-04 and TA-05 and OI-05 (provisional behaviour may be implemented only if each stays in one named place). |
| Required level at exit | Level 4; Level 5 for the browser journeys. Real locality results are Level 5 only when the owner-approved gazetteer exists (OI-05). |
| Tasks whose verification closes the phase | IMP-165 |
| Gate evidence | None |
| Owner review | Not performed |
| Exit decision | Not decided |
| Milestone | m5 (proposed, unconfirmed): all 61 features implemented and individually tested. Status: not established. |

Exit criteria:

1. API-09, API-10, API-34 to API-36, API-38 and API-41 pass their integration tests; community rules (window of 1,000, cap of 200, one card per issue, ranking, own included in the map and excluded from the feed) are tested.
2. The privacy tests show that no community, tracking, statistics or CSV response exposes a reporter name, e-mail, phone, fingerprint, home location or supporter identity.
3. SCR-01, SCR-02, SCR-08, SCR-09 and SCR-10 pass their component tests and the visitor and community journeys VJ-01 to VJ-07 and CJ-07 to CJ-10.
4. Nothing escalates, notifies or reorders work (EX-01 to EX-15 absent).

Open items that affect this phase: OI-05, TA-03, TA-04, TA-05, AF-06, AF-07, AF-08, AF-11, DO-03, DA-06.

#### Phase 9 — Integration and end-to-end verification

| Item | Record |
|---|---|
| Entry conditions | Phase 6, 7 and 8 exits. |
| Required level at exit | Level 4 (tests passed) and Level 5 (runtime verified in the integrated host and browsers). |
| Tasks whose verification closes the phase | IMP-183 |
| Gate evidence | None |
| Owner review | Not performed |
| Exit decision | Not decided |
| Milestone | None proposed |

Exit criteria:

1. Every endpoint is covered by the inventory and authorisation-matrix tests; PERM-01 to PERM-48 are each asserted.
2. The concurrency suite passes in twenty consecutive runs; the forced-deadlock cases depend on the spike S-02 outcome.
3. The Playwright suite passes in English and Hindi with the CSP-violation listener reporting zero violations.
4. The traceability report maps every requirement to at least one test or a named demonstration step (SC-P-01).

Open items that affect this phase: S-02 and S-09 outcomes; DA-04 container query support; DO-05 Hindi wording; judgement items that need the owner.

#### Phase 10 — Final quality and acceptance

| Item | Record |
|---|---|
| Entry conditions | Phase 9 exit. |
| Required level at exit | Level 6, product-owner accepted, for the acceptance tasks; Level 5 for everything else. |
| Tasks whose verification closes the phase | IMP-196 |
| Gate evidence | None |
| Owner review | Not performed |
| Exit decision | Not decided |
| Milestone | m6 (proposed, unconfirmed): acceptance. Status: not established. |

Exit criteria:

1. scripts/build.ps1 is clean, scripts/test.ps1 and the Playwright suite are green on a recorded commit.
2. Each of VC-01 to VC-45 has a recorded result; items that need owner decisions (VC-41 to VC-45) are recorded as open if the owner has not decided.
3. The performance shortfall, if any, is recorded (SC-P-07); no unresolved high dependency finding remains.
4. The product owner states acceptance in writing. Only then does any task move to Accepted.

Open items that affect this phase: OI-02 (stays open for any public use), every owner decision still open at acceptance.

## 11. Change history

| Date | Change | Related task / phase | Evidence | Updated by |
|---|---|---|---|---|
| 2026-12-14 | TRACKER.md v1.0 created (Draft) from the current plan baseline: IMPLEMENTATION_PLAN.md v1.0, 11 phases, 196 tasks, all Not started. Task statuses were not changed by creating this file, including IMP-035. | All | Plan §19 baseline; documents only, no code or run | AI assistant (for the product owner) |
| 2026-12-14 | Review corrections to v1.0 (still Draft). (1) TA-17 required owner action now cites IMP-119, the task the plan maps to TA-17 (plan §14.17); IMP-029 (OI-05) and IMP-030 (TA-03 to TA-05) were wrong for TA-17. (2) Withdrawn defined as a disposition separate from the six execution statuses: Withdrawal column added to the register, withdrawal record (section 5.12) added, Withdrawn column added to the phase table, dashboard, formula, status vocabulary and update procedure revised. No task status, count or source document was changed; withdrawn tasks remain 0 and completion remains 0.0%. | Section 8 (TA-17); sections 3, 4, 5, 12 | Plan §14.17, §18.2, §20.1, §20.3 | AI assistant (for the product owner) |
| 2026-12-14 | Final approval corrections to v1.0 (still Draft). (1) The section 4 phase table separator row had 2 columns; it now has the 11 columns of the header, so the table renders as one table. No count or value changed. (2) The Not started row of the section 12 state table now says that “every task was Not started” describes the initial baseline of 2026-12-14 only, and points to the register and dashboard for current states, instead of “Every task is in this state in this version”. The state meaning and allowed transitions are unchanged from plan §20.1. | Sections 4 and 12 | Plan §20.1; no task status, count or source document changed | AI assistant (for the product owner) |
| 2026-12-14 | Cross-document consistency pass on v1.0 (still Draft). Section 1 (authoritative sources) and source note SN-01 now record DATABASE_SCHEMA.md v1.0 as Approved at documentation and design level (owner approval of 2026-12-13; the document's own status line was corrected on 2026-12-14). No task, status, count, dependency, priority, phase gate, open item or evidence was changed. The MySQL, EF Core, Oracle provider, migration and runtime verification obligations stay unverified and open. | None (document control and source note SN-01) | Read-back of the DATABASE_SCHEMA.md status row and change log; documents only, no code or run | AI assistant (for the product owner) |
| 2026-12-14 | First execution session (still Draft). (1) The owner’s execution instruction recorded: plan authorized as the execution baseline (Section 1 plan row, Baseline row, BLK-10 Resolved, Phase 0 entry condition met). (2) IMP-001, IMP-005 and IMP-006 set to Verified; IMP-002 and IMP-003 set to Implemented awaiting verification with their remaining evidence named (statuses went directly from Not started because the work was done and checked in the same session; IMP-003 predates its dependency IMP-002 being Verified because the owner had already created the schemas). (3) Dashboard, phase table (Phase 0 now In progress) and the Dependency state column of section 6 recomputed from the register: 191 Not started, 2 Implemented awaiting verification, 3 Verified, 0 Accepted, 3 of 196 complete (1.5%). (4) BLK-01 note added; it stays Open. (5) Section 9.1 evidence rows added. | Phase 0; IMP-001 to IMP-006; BLK-01, BLK-10 | Section 9.1 | AI assistant (for the product owner) |
| 2026-12-14 | IMP-007 (spike S-16) Verified: Passed at Level 5 (details in the IMP-007 register cell and section 9.1). Section 10.2 outcome for IMP-007 changed from Not run to Passed; section 9.3 updated. Counts recomputed from the register: Phase 0 has 29 Not started, 2 awaiting verification, 4 Verified; overall 190 Not started, 4 of 196 complete (2.0%). 19 of the 20 gate checks remain not run. | IMP-007; Phase 0 | Section 9.1; section 10.2 | AI assistant (for the product owner) |
| 2026-12-14 | IMP-014 (spike S-07) set to Blocked: outcome Failed (section 10.2), blocker BLK-11 raised, section 9.1 and 9.3 updated; IMP-015 now waits on a Blocked dependency. Counts recomputed from the register. Nothing in a source document was changed. | IMP-014; BLK-11; Phase 0 | Section 9.1; section 10.2 | AI assistant (for the product owner) |
| 2026-12-14 | IMP-016 (spike S-09) set to Blocked: outcome Failed (section 10.2), blocker BLK-12 raised, sections 9.1 and 9.3 updated. Counts recomputed from the register. Nothing in a source document was changed. | IMP-016; BLK-12; Phase 0 | Section 9.1; section 10.2 | AI assistant (for the product owner) |
| 2026-12-14 | Owner deviation recorded: the owner chose to start IMP-036 to IMP-050 before IMP-027 is complete (plan section 1.2, section 7.3 and change log; Phase 1 entry-condition cell in 10.3; dashboard Current phase). IMP-036 set to Verified (register cell and 9.1). Source note SN-05 added. Counts recomputed from the register: 187 Not started, 2 Blocked, 2 awaiting verification, 5 Verified; 5 of 196 complete (2.6%); Phase 1 In progress. The Phase 0 gate record is still incomplete. RULES G-01, G-02 and G-30 were closed by the owner the same day. | IMP-036; Phase 1; SN-05 | Section 9.1 | AI assistant (for the product owner) |
| 2026-12-14 | IMP-037 set to Verified (register cell and 9.1). Counts recomputed from the register: 186 Not started, 2 Blocked, 2 awaiting verification, 6 Verified; 6 of 196 complete (3.1%); Phase 1 has 13 Not started and 2 Verified. | IMP-037; Phase 1 | Section 9.1 | AI assistant (for the product owner) |
| 2026-12-14 | IMP-038 set to Verified (register cell and 9.1). Counts recomputed from the register: 185 Not started, 2 Blocked, 2 awaiting verification, 7 Verified; 7 of 196 complete (3.6%); Phase 1 has 12 Not started and 3 Verified. Root files global.json (test runner) and .editorconfig (CA1707 for tests) were extended; both are recorded in the IMP-038 cell. | IMP-038; Phase 1 | Section 9.1 | AI assistant (for the product owner) |
| 2026-12-15 | Git work recorded: the owner authorised branch, commit and push-branch by the assistant (RULES AI-12). Branch feature/IMP-036-backend-foundation holds three local commits (IMP-036, IMP-037, IMP-038); the push to origin was refused with HTTP 403 (the signed-in GitHub account shubham-gauttam has no write access to shubham-2204/CivicPulse), so nothing is on GitHub yet. Documents stay uncommitted at the owners choice. No task status changed. | IMP-036 to IMP-038 | git log of the branch | AI assistant (for the product owner) |
| 2026-12-15 | IMP-039 set to Verified (register cell and 9.1). Counts recomputed from the register: 184 Not started, 2 Blocked, 2 awaiting verification, 8 Verified; 8 of 196 complete (4.1%); Phase 1 has 11 Not started and 4 Verified. | IMP-039; Phase 1 | Section 9.1 | AI assistant (for the product owner) |
| 2026-12-16 | IMP-040 set to Verified (register cell and 9.1). Owner instruction recorded: CivicPulse commits use shubham-2204 only with no AI/tool trailer (existing commits left unchanged). Counts recomputed from the register: 183 Not started, 2 Blocked, 2 awaiting verification, 9 Verified; 9 of 196 complete (4.6%); Phase 1 has 10 Not started and 5 Verified. | IMP-040; Phase 1 | Section 9.1 | AI assistant (for the product owner) |
| 2026-12-16 | IMP-041 set to Verified (register cell and 9.1). Counts recomputed: 182 Not started, 2 Blocked, 2 awaiting verification, 10 Verified; 10 of 196 complete (5.1%); Phase 1 has 9 Not started and 6 Verified. | IMP-041; Phase 1 | Section 9.1 | AI assistant (for the product owner) |
| 2026-12-16 | IMP-042 set to Verified (register cell and 9.1). Counts recomputed: 181 Not started, 2 Blocked, 2 awaiting verification, 11 Verified; 11 of 196 complete (5.6%); Phase 1 has 8 Not started and 7 Verified. | IMP-042; Phase 1 | Section 9.1 | AI assistant (for the product owner) |
| 2026-12-16 | IMP-043, IMP-044, IMP-045, IMP-046 set to Verified (batch). Counts: 177 Not started, 2 Blocked, 2 awaiting verification, 15 Verified; 15 of 196 complete (7.7%); Phase 1 has 4 Not started and 11 Verified. | IMP-043..046; Phase 1 | Section 9.1 | AI assistant (for the product owner) |
| 2026-12-17 | IMP-047, IMP-048, IMP-049, IMP-050 set to Verified (batch). Counts: 173 Not started, 2 Blocked, 2 awaiting verification, 19 Verified; 19 of 196 complete (9.7%); Phase 1 has 0 Not started and 15 Verified (all Phase 1 register tasks Verified; Phase 1 exit still waits on IMP-027 / gate). | IMP-047..050; Phase 1 | Section 9.1 | AI assistant (for the product owner) |
| 2026-12-17 | Owner approved Phase 0 dispositions S07-B, S09-NONCE-MULTI, S09-LEAFLET-DEP-PATCH, S09-MC-ESM; deferred all section 4.2 items (remain open, not approved). S-07 outcome remains Failed. S-09 re-run Passed 79/79 after implementing dispositions. S-01 Passed. TRD amendments drafted for review (`docs/setup/TRD_AMENDMENTS_DRAFT_S09_S07.md`), not applied. BLK-11/12 remain open until pipeline/TRD apply. | IMP-014; IMP-016; IMP-008; BLK-11; BLK-12; §4.2 deferred | Section 10.2; PHASE0_DECISION_REPORT; TRD draft | AI assistant (for the product owner) |
| 2026-12-17 | IMP-002, IMP-003, IMP-004 set to Verified after owner login-path credentials. OI-04 and BLK-01 closed. Counts: 172 Not started, 2 Blocked, 0 awaiting verification, 22 Verified; 22 of 196 complete (11.2%); Phase 0 has 26 Not started, 2 Blocked, 7 Verified. BLK-11/12 dispositions still owed before those Failed spikes can be disposed. | IMP-002..004; OI-04; BLK-01 | Section 9.1; spikes log | AI assistant (for the product owner) |
| 2026-12-17 | Phase 0 gate IMP-027 Verified; remaining spike/probe IMPs Verified from evidence; TRD amendments applied; BLK-12 closed; owner proceeded into Phase 2. Dashboard reconciled to register (Phase 0: 26 Verified, 8 Not started, 1 Blocked). | IMP-027; Phase 0→2 | IMP027_GATE_RECORD_DRAFT; TRD.md | AI assistant (for the product owner) |
| 2026-12-17 | IMP-051 set to Verified (EF Core + empty CivicPulseDbContext + UTC/utf8mb4 connection settings). Counts recomputed from the register: 153 Not started, 1 Blocked, 42 Verified; 42 of 196 complete (21.4%); Phase 2 In progress (15 Not started, 1 Verified). Next: IMP-052. | IMP-051; Phase 2 | Section 9.1 | AI assistant (for the product owner) |

## 12. Update procedure

**Allowed task state changes** (plan §20.1):

| State | Meaning | Allowed next states |
|---|---|---|
| Not started | No work has begun. At the initial baseline recorded on 2026-12-14, every task was Not started. This statement describes the initial baseline only; current task states are shown in the register (section 5) and the dashboard (section 3). | In progress, Blocked |
| In progress | Work has begun. Nothing is claimed. | Blocked, Implemented awaiting verification |
| Blocked | An external fact, an owner decision or an unmet dependency stops the task. The blocker is named in the Evidence column. | In progress |
| Implemented awaiting verification | The work is written (Level 2, and Level 3 where it applies) but the Verification column is not yet satisfied. | In progress (defect found), Verified |
| Verified | The Verification column is satisfied at the level of plan §16.3, with evidence recorded. | In progress (a later change reopens it), Accepted |
| Accepted | The product owner has accepted it in writing (Level 6). | In progress (the owner reopens it) |

**Steps for every update.**

1. Identify the IMP task (and phase) concerned.
2. Confirm its dependencies in plan §8 and its blockers in section 7; check that no open item it touches (section 8) changes what may be claimed.
3. Change the status only along the transitions above, and only to the state the evidence supports. Withdrawal is not a status change; it follows the withdrawal disposition rules below.
4. Record the evidence in the Evidence / Blocker cell and in section 9.1: the commit, the command, the environment and the actual outcome, or the owner’s written statement, or the named blocker.
5. Keep unresolved dependencies and open items visible; a task that depends on an open item stays Conditional and its cell says which part is unaffected.
6. Update the dashboard (section 3) and the phase table (section 4), including the withdrawn and active counts, so that counts reconcile with the register, and set the Last updated date.
7. Update the phase-gate record (section 10): gate evidence, the 20-check outcomes, owner review and exit decision where they apply.
8. Add a change-history entry (section 11) with the date, the change, the related task or phase, the evidence and who updated it.
9. Never mark a task Verified or Accepted on assertion alone. Verified needs the task’s own criteria met at the required level with evidence recorded; Accepted needs the owner’s explicit written acceptance.
10. If a later change invalidates the evidence of a Verified or Accepted task, set it back to In progress, say why in its cell and in section 11, and update the counts.

**Further rules.**

- A Failed Phase 0 check is shown as Blocked with the blocker named; a Not run check stays in its earlier state (plan §16.5).
- Changes to a requirement, task, dependency, priority, phase, criterion or decision are made in the owning source document, never here.
- Task, phase, decision and blocker identifiers are never renumbered or reused.
- Staging, committing and pushing are done only when the owner explicitly asks (TRD §29).

**Withdrawal disposition** (plan §20.3). Withdrawn is a disposition, not a seventh execution status. The six statuses above are unchanged.

- **Field.** The Withdrawal column of the register holds None (the default) or Withdrawn (WD-nn, the record in section 5.12).
- **Approval.** A task is marked Withdrawn only after the product owner has explicitly approved the withdrawal in writing. Without that approval and its date recorded in section 5.12, the Withdrawal field stays None. Neither the tracker nor the assistant may withdraw a task on its own.
- **What is kept.** The IMP number, phase, title, priority, blocking status and last Status stay in the register row. Section 5.12 records the reason, the approval evidence, the approval date and the date recorded. The change history (section 11) gets an entry. The task is never deleted, renumbered or reused.
- **Interaction with the six statuses.** The two fields are independent. Marking a task Withdrawn does not change its Status cell, and no status value “Withdrawn” exists. The Status cell keeps the last execution status the task had, for history only; it is no longer updated, the transitions of plan §20.1 no longer apply to it, and the Evidence / Blocker cell says “Withdrawn: WD-nn”. A withdrawn task is never treated as Verified or Accepted, whatever its retained Status says.
- **Counting.** Withdrawn tasks stay in Total tasks and in the phase totals. They are excluded from Active tasks, from each of the six status counts, and from the completion numerator and denominator. Total tasks = active tasks + withdrawn tasks, and the six status counts add up to the active tasks.
- **Dependencies.** The plan does not say that withdrawing a task satisfies the tasks that depend on it. The tracker does not assume it: any consequence for dependent tasks is a plan change decided by the owner and made in the plan (plan §20.3), not here.
- **Reinstatement.** The plan defines none. If the owner wants a withdrawn task reinstated, that is an owner decision made through the plan, recorded here as a change-history entry; this tracker adds no rule for it.
- **This tracker does not decide withdrawals.** It records a withdrawal only after the owner has approved it and the plan itself has been changed as plan §20.3 requires; the entry cites both.
