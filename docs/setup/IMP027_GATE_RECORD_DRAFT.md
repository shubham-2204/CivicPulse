# Phase 0 gate record (IMP-027) — draft for owner review

**Date:** 2026-12-17  
**Status:** Owner proceeded 2026-12-17 — gate accepted; IMP-027 Verified. TRD amendments applied. §4.2 still deferred.  
**TRD.md:** amendments from `TRD_AMENDMENTS_DRAFT_S09_S07.md` **applied** 2026-12-17.  
**Section 4.2:** still deferred/open (not approved).

## MySQL verification (separate from the 20)

| Item | Outcome |
|---|---|
| IMP-004 / OI-04 | Passed (2026-12-17) |

## 20 checks

| ID | Check | Outcome | Notes |
|---|---|---|---|
| IMP-007 | S-16 packages | Passed | |
| IMP-008 | S-01 migration/CHECK/collation | Passed | CreateTables DDL path; Migrate+seed in S-03 |
| IMP-009 | S-02 locks 1205/1213 | Passed | |
| IMP-010 | S-03 HasData 9+16 | Passed | |
| IMP-011 | S-04 Devanagari | Passed | |
| IMP-012 | S-05 LIKE escape | Passed | |
| IMP-013 | S-06 LONGBLOB 6 MiB | Passed | |
| IMP-014 | S-07 SkiaSharp metadata | **Failed** | Disposition **S07-B** (Variant B). Not relabelled Passed. |
| IMP-015 | S-08 edge cases | Passed | Under Variant B |
| IMP-016 | S-09 CSP integrated | **Passed** (re-run) | First run Failed; dispositions S09-NONCE-MULTI, S09-LEAFLET-DEP-PATCH, S09-MC-ESM; re-run 79/79 |
| IMP-017 | S-10 Photon | Passed | Gazetteer fallback observed |
| IMP-018 | S-11 duplicate key 1062 | Passed | |
| IMP-019 | S-12 DATETIME(6) | Passed | |
| IMP-020 | S-13 GroupBy COUNT DISTINCT | Passed | |
| IMP-021 | S-14 Respawn | Passed | |
| IMP-022 | S-15 cookies/CSRF | Passed | HttpClient core; browser dual-mode left as OBS |
| IMP-023 | Probe CHECK on FK cols | Passed | |
| IMP-024 | Probe schema features | Passed | |
| IMP-025 | Probe enum literals | Passed | OBS: default EF stores member names (DBO-03) |
| IMP-026 | Probe worst-case photo | Passed | 20 MiB OK |

## Failed dispositions

1. **S-07 / BLK-11:** S07-B — production pipeline = untagged decode. Spike stays Failed.  
2. **S-09 / BLK-12:** dispositions applied in spike harness; re-run Passed. BLK-12 stays open until TRD amendments are applied.

## Owner actions still needed for Phase 0 exit

1. Review this gate record.  
2. Approve applying `TRD_AMENDMENTS_DRAFT_S09_S07.md` into `TRD.md` (or revise it).  
3. Section 4.2 items remain deferred until you decide.  
4. Optional: browser dual-mode confirmation for S-15 (d)(e) if you want that before exit.

Logs: `C:\Projects\CivicPulse-spikes\logs\`
