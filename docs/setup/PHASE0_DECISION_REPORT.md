# Phase 0 — consolidated owner decision report

**Status:** explanatory only. No blocker closed and no approved source document
amended by this file. BLK-11 and BLK-12 stay Open until you approve codes.

**Already closed (unrelated to S-07/S-09):** IMP-002 / IMP-003 / IMP-004 Verified;
OI-04 and BLK-01 closed by MySQL evidence on 2026-12-17.

---

## 1. S-07 / BLK-11 — image pipeline options

Spike result (SkiaSharp 4.159.0): header-only read and 20 000 px reject **Passed**.
Metadata-free re-encode **Failed** for some decode variants (overall 25/30).

| Variant | Meaning | Spike result |
|---|---|---|
| **A** | Decode keeping the codec colour space, then re-encode | **Fail** — JPEG keeps APP2; Display-P3 PNG keeps iCCP (encoder writes a profile) |
| **B** | Decode into an **untagged** surface, then re-encode | **Pass** — no TRD §15.4 markers on any of the four fixtures |
| **C** | Decode into an explicit sRGB surface, then re-encode | **Fail** on JPEG (APP2); PNG Display-P3 OK via sRGB chunk |

### What `S07-B` selects

Adopt **variant B** as the production sanitiser path: always decode into an
untagged bitmap before re-encoding JPEG/PNG.

| Consequence | Detail |
|---|---|
| Meets TRD §15.4 marker rule | Spike showed zero survivors for B |
| Colour | TRD §15.4 already accepts slight colour shift for wide-gamut images when profiles are stripped |
| Unlocks | IMP-015 (S-08) and later IMP-108 can proceed on that pipeline |
| Does **not** | Change SkiaSharp version; rewrite TRD until you ask for an amendment; mark S-07 Passed (outcome stays **Failed** with disposition “use B”) |

### Alternatives (if you reject B)

| Code | Meaning |
|---|---|
| `S07-OTHER` | You name another approach (different encoder path, library, etc.). IMP-015 stays blocked until specified. |

---

## 2. S-09 / BLK-12 — three separate decisions

### 2.1 Nonce template token (`S09-NONCE-MULTI` vs other)

**Fact:** Angular’s production build copies the `ngCspNonce` value onto every
emitted `<script>`, `<link>`, and `<style>` that needs a nonce. With
`inlineCritical: false`, the built `index.html` contains the placeholder
`__CP_NONCE__` **more than once** (spike: 3; with critical CSS inlining, 6).
TRD §11.5 / §30.4 currently require each of `__CP_NONCE__`, `__CP_LANG__`,
`__CP_THEME__` to appear **exactly once**, so the host **refuses to start** on
a real Angular build.

**What `S09-NONCE-MULTI` means:** change the host rule (via a future TRD
amendment you approve) so `__CP_NONCE__` may appear N times and the host
replaces **all** occurrences with the **same** per-response nonce.

**Security implications of allowing multiple replacements**

| Topic | Assessment |
|---|---|
| CSP strength | **Unchanged.** One HTTP response still has one nonce value. Every element in that response that needs a nonce gets that same value. That is normal Angular + CSP practice. |
| Cross-response reuse | **Unchanged.** A new nonce is still generated per response; replace-all does not share nonces across responses. |
| What “exactly once” was guarding | Mostly **template integrity** (catch a broken/missing placeholder), not a stronger CSP. Multiple identical placeholders + replace-all is equivalent to Angular expanding one logical nonce into many attributes. |
| Residual risks | (1) A future broken build could put the literal token in an unexpected place — mitigated by start-up checks that the token still appears ≥1 time and that no unsubstituted `__CP_*` remains after replace. (2) `__CP_LANG__` / `__CP_THEME__` should stay exactly-once unless you decide otherwise. |
| If you refuse MULTI | App cannot boot in integrated mode with the current Angular output unless you choose another delivery (`S09-NONCE-OTHER`: e.g. inject nonce only via middleware rewriting without relying on duplicated placeholders — still needs a designed TRD change). |

**No TRD text is amended until you approve.**

### 2.2 Leaflet `data:` GIF — private patch **not** recommended; supported alternative

**Fact:** Leaflet 1.9.4 (`leaflet-src.js` ~line 211) defines a **module-local**

`var emptyImageUrl = 'data:image/gif;base64,...'`

TileLayer’s `_abortLoading` / `_removeTile` / `_tileReady` close over that
local. Assigning `L.Util.emptyImageUrl` at runtime **does nothing** (spike-tested).
TRD CSP `img-src` does **not** allow `data:`, so the browser reports violations
when tiles are aborted/removed (functionality still works).

| Option | Status |
|---|---|
| `S09-LEAFLET-PATCH` (re-declare three private TileLayer methods) | Spike-tested; **you asked not to adopt this yet** — held |
| `S09-LEAFLET-DATA` (allow `data:` in `img-src`) | Weakens CSP; contradicts current TRD §11.5 / TD-23 |
| **`S09-LEAFLET-DEP-PATCH` (recommended investigation)** | **Supported alternative that preserves CSP** |

**Recommended alternative `S09-LEAFLET-DEP-PATCH`:**

1. Ship a same-origin 1×1 GIF at e.g. `/assets/leaflet-empty.gif` (`img-src 'self'`).
2. At install time, patch Leaflet’s dist (`patch-package` or equivalent) so the
   hardcoded `data:image/gif;base64,...` string becomes `'/assets/leaflet-empty.gif'`.
3. Because TileLayer already closes over that module `var`, **no private API**
   and **no CSP change**.

| Consequence | Detail |
|---|---|
| CSP | Unchanged (`data:` still forbidden) |
| Maintenance | Pin Leaflet 1.9.4; refresh the patch when upgrading |
| Risk | Patch must cover both `leaflet.js` and `leaflet-src.js` if both can load |
| Verification | Re-run S-09 with CSP-violation listener = 0 |

Reply `S09-LEAFLET-DEP-PATCH` to select this, or `S09-LEAFLET-OTHER` with your own approach.

### 2.3 Markercluster 2.0.0 — evidence from installed package

From `C:\Projects\CivicPulse-spikes\spike-web\node_modules\leaflet.markercluster@2.0.0`:

| Item | Evidence |
|---|---|
| Version | `"version": "2.0.0"` |
| Module type | `"type": "module"` |
| Export | `"exports": { ".": { "types": "./dist/types/index.d.ts", "default": "./src/index.js" } }` |
| Named export | `src/index.js` → `export { MarkerCluster } from './MarkerCluster.js'` and `export *` from `MarkerClusterGroup.js` |
| CSS | `dist/MarkerCluster.Default.css` (also `"style": "dist/MarkerCluster.Default.css"`; export `./dist/*.css`) |
| Types | `./dist/types/index.d.ts` (Leaflet **2**-oriented; with `@types/leaflet` 1.9.x the cluster is not typed as `L.Layer`) |
| Peer | `"leaflet": "^1.9.0 \|\| ^2.0.0-beta.1"` |

**Spike approach that worked (`S09-MC-ESM`):**

```ts
import { MarkerClusterGroup } from 'leaflet.markercluster';
// styles: import 'leaflet.markercluster/dist/MarkerCluster.Default.css'
const cluster = new MarkerClusterGroup();
map.addLayer(cluster as unknown as L.Layer); // cast required under Leaflet 1.9 typings
```

There is **no** `L.markerClusterGroup` factory in 2.0.0. `@types/leaflet.markercluster` 1.5.6 does **not** match this package.

---

## 3. Which spikes can run without S-07 / S-09 decisions

| Can run now (independent of BLK-11/12) | Needs decision first |
|---|---|
| **S-01** IMP-008 (EF migration / CHECK / collation) — needs MySQL ✓ | **S-08** IMP-015 — depends on IMP-014 disposition (**S07-***) |
| **S-02** IMP-009 (row locks / 1205 / 1213) | **S-09** IMP-016 — already executed **Failed**; disposition (**S09-***) before gate treats it as disposed |
| **S-03** IMP-010 (HasData seed) — after S-01 | Re-run / amend path for S-09 only after Leaflet+nonce+MC choices |
| **S-04** IMP-011 (Devanagari) — after S-01 | |
| **S-05** IMP-012 (LIKE escape) — after S-01 | |
| **S-06** IMP-013 (LONGBLOB 6 MiB) — after S-01 | |
| **S-10** IMP-017 (Photon) — no MySQL | |
| **S-11** IMP-018 (1062) — after S-01 | |
| **S-12** IMP-019 (DATETIME(6)) — after S-01 | |
| **S-13** IMP-020 (GroupBy / COUNT DISTINCT) — after S-01 | |
| **S-14** IMP-021 (Respawn) — after S-03 | |
| **S-15** IMP-022 (cookies / antiforgery) — no S-07/S-09 decision | |
| **Probes** IMP-023, 024, 025 — after S-01 | **IMP-026** after S-06 (photo size); may need owner only if limit hit |
| **S-16** IMP-007 | Already Verified |

**IMP-027** needs all 20 outcomes listed; Failed items need a **recorded disposition**
(your codes). Independent spikes can be executed and recorded as Passed/Failed
**without** closing BLK-11/12.

---

## 4. All remaining owner decisions (one list)

### 4.1 Must answer before IMP-027 dispositions for Failed spikes

| Code to reply | Topic |
|---|---|
| `S07-B` or `S07-OTHER: …` | Image sanitiser path |
| `S09-NONCE-MULTI` or `S09-NONCE-OTHER: …` | Nonce placeholder multiplicity (TRD amendment later) |
| `S09-LEAFLET-DEP-PATCH` or `S09-LEAFLET-OTHER: …` (or later revisit private patch) | Leaflet empty image without weakening CSP |
| `S09-MC-ESM` or `S09-MC-OTHER: …` | Markercluster import/CSS/typing |

### 4.2 Do not block IMP-027 (reply `defer` or decide)

| ID | Ask | Suggested if you want a default |
|---|---|---|
| OI-02 | Third-party licence/terms before public/shared use | `defer` |
| OI-05 / DBO-05 | Gazetteer provenance / locality set | `defer` (invented fixture only) |
| TA-03, TA-04, TA-05 | Community window / supporters / zone centre | `defer` (isolated per TRD §33.2) |
| TA-17 / SN-02 | Post-register area in sessionStorage | Confirm or correct |
| AF-01 | Post-delete navigation | SCR-07 Active tab (proposal) |
| AF-02 | Dashboard tile destinations | Static (DA-06) |
| AF-03 | Wizard steps / duplicates UI | Server authoritative |
| AF-04 | Return-to after sign-in | Landing only |
| AF-05 | Loading presentation | DA-07 |
| AF-06 | Services / How it works | In-page on home |
| AF-07 / PD-01 / PD-02 | URL query params + `/error/:kind` | Confirm plan proposals |
| AF-10 | Unsaved input after expiry | No action |
| AF-11 | Staff nav Community map only | Confirm |
| DO-03…DO-09, DA-13 | Wording, brand, font, touch | Provisional OK |
| DBO-01 | Reference unique collision | Retry vs 500 |
| DBO-02 | administration_events.note text | |
| DBO-06 | Split migration/runtime DB accounts | Keep single app user |
| DBO-07 | Anonymous REPORTED Hindi note | |
| PD-03 | Milestone tags m1–m6 | Confirm or change |
| SN-05 | JsonWebTokens / NU1903 before Phase 3 | Pin / bump / suppress |

---

## 5. Suggested reply template

```text
S07-B
S09-NONCE-MULTI
S09-LEAFLET-DEP-PATCH
S09-MC-ESM
defer all section 4.2
```

Or change any line. Until you send this, BLK-11/12 stay Open and no approved
source document is edited.
