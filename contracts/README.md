# Golden JSON contracts

Shared snapshot files for TRD §27.5 / TD-43 (IMP-049 infrastructure, IMP-166 snapshot set).

- Integration tests assert live API JSON against these files.
- Frontend unit tests load the same files as fixtures.
- TypeScript interfaces for each area live under `frontend/src/app/core/contracts/`
  (hand-written; no code generator). The Node fixture loader is
  `frontend/src/testing/golden.ts` (test-only).
- Change a snapshot only on purpose. A changed shape fails the other side until
  that side is updated.

## Snapshot set

| File | Endpoint | Shape (TRD) |
|---|---|---|
| `health.get.json` | API-01 | Health |
| `catalogue.get.json` | API-07 | Catalogue |
| `me.complaints.get.json` | API-19 | `{ page: Page<ComplaintListItem>, counts }` (§9.7) |
| `admin.complaints.get.json` | API-22 | `Page<ComplaintListItem>` with assigned officer (§9.7) |
| `complaint.detail.get.json` | API-23 | `ComplaintDetail`, owner view (§9.15) |
| `complaint.detail.closed.get.json` | API-23 | `ComplaintDetail`, administrator view of a closed complaint (§9.15) |
| `community.map.get.json` | API-34 | `{ area, items: CommunityCard[] }` (§9.10) |
| `community.issue.get.json` | API-36 | `CommunityIssueSummary` (§9.10) |
| `insights.citizen.get.json` | API-38 | `Insights` without `departmentWorkload` (§9.15) |
| `insights.admin.get.json` | API-38 | `Insights` with `departmentWorkload` (§9.15) |
| `admin.dashboard.get.json` | API-39 | `AdminDashboard` (§9.15) |
| `officer.dashboard.get.json` | API-40 | `OfficerDashboard` (§9.15) |
| `public.statistics.get.json` | API-09 | Public statistics (§9.4) |
| `public.tracking.get.json` | API-10 | Public tracking (§9.4) |
| `problem.report-not-found.json` | API-23 | Problem details without field errors (§8.4) |
| `problem.validation.json` | API-03 | Problem details with field errors (§8.4) |

The IMP-166 files are written by `GoldenContractTests` from a seeded scenario in
`civicpulse_test`. Values that change between runs are replaced by
`GoldenNormalizer`: database ids are renumbered per kind in order of first
appearance, references become `CP-REF-n`, instants become
`2026-01-01T00:00:00Z` and `traceId` becomes `TRACE-ID`. Catalogue ids and every
other value are the real response.

## Regenerating

Run the integration tests with `CIVICPULSE_UPDATE_GOLDEN=1` to rewrite the
snapshots from live responses, then review the diff before committing. Never
edit a snapshot by hand to make a test pass.
