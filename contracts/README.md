# Golden JSON contracts

Shared snapshot files for TRD §27.5 / TD-43 (IMP-049).

- Integration tests assert live API JSON against these files.
- Frontend unit tests load the same files as fixtures.
- TypeScript interfaces for each area live under `frontend/src/app/core/contracts/`
  (hand-written; no code generator). The Node fixture loader is
  `frontend/src/testing/golden.ts` (test-only).
- Change a snapshot only on purpose (RULES INT-18). A changed shape fails the
  other side until that side is updated.
