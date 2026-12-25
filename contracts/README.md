# Golden JSON contracts

Shared snapshot files for the CivicPulse API.

- Integration tests assert live API JSON against these files.
- Frontend unit tests load the same files as fixtures.
- TypeScript interfaces for each area live under `frontend/src/app/core/contracts/`
  (hand-written; no code generator). The Node fixture loader is
  `frontend/src/testing/golden.ts` (test-only).
- Change a snapshot only on purpose. A changed shape fails the other side until
  that side is updated.

## Snapshot set

| File | Endpoint | Shape |
|---|---|---|
| `health.get.json` | `GET /api/v1/health` | Health |
| `session.visitor.get.json` | `GET /api/v1/session` | Session for a visitor |
| `session.citizen.get.json` | `GET /api/v1/session` | Session for a signed-in citizen, without email |
| `catalogue.get.json` | `GET /api/v1/catalogue` | Catalogue |
| `me.complaints.get.json` | `GET /api/v1/me/complaints` | `{ page: Page<ComplaintListItem>, counts }` |
| `admin.complaints.get.json` | `GET /api/v1/admin/complaints` | `Page<ComplaintListItem>` with assigned officer |
| `complaint.detail.get.json` | `GET /api/v1/complaints/{id}` | `ComplaintDetail`, owner view |
| `complaint.detail.closed.get.json` | `GET /api/v1/complaints/{id}` | `ComplaintDetail`, administrator view of a closed complaint |
| `community.map.get.json` | `GET /api/v1/community/map` | `{ area, items: CommunityCard[] }` |
| `community.issue.get.json` | `GET /api/v1/community/issues/{id}` | `CommunityIssueSummary` |
| `insights.citizen.get.json` | `GET /api/v1/insights` | `Insights` without `departmentWorkload` |
| `insights.admin.get.json` | `GET /api/v1/insights` | `Insights` with `departmentWorkload` |
| `admin.dashboard.get.json` | `GET /api/v1/admin/dashboard` | `AdminDashboard` |
| `officer.dashboard.get.json` | `GET /api/v1/officer/dashboard` | `OfficerDashboard` |
| `public.statistics.get.json` | `GET /api/v1/public/statistics` | Public statistics |
| `public.tracking.get.json` | `GET /api/v1/public/tracking/{reference}` | Public tracking |
| `problem.report-not-found.json` | `GET /api/v1/complaints/{id}` | Problem details without field errors |
| `problem.validation.json` | `POST /api/v1/auth/register` | Problem details with field errors |

The snapshot files are written by `GoldenContractTests` from a seeded scenario in
`civicpulse_test`. Values that change between runs are replaced by
`GoldenNormalizer`: database ids are renumbered per kind in order of first
appearance, references become `CP-REF-n`, instants become
`2026-01-01T00:00:00Z` and `traceId` becomes `TRACE-ID`. Catalogue ids and every
other value are the real response.

## Regenerating

Run the integration tests with `CIVICPULSE_UPDATE_GOLDEN=1` to rewrite the
snapshots from live responses, then review the diff before committing. Never
edit a snapshot by hand to make a test pass.
