# Draft TRD amendments (S-07 / S-09) — for owner review only

**Status:** Draft. **Do not treat as applied.** `TRD.md` is unchanged until you
approve this text (or a revised version) and explicitly ask for the amendment
to be written into `TRD.md`.

Source decisions (2026-12-17): `S07-B`, `S09-NONCE-MULTI`, `S09-LEAFLET-DEP-PATCH`,
`S09-MC-ESM`. Section 4.2 items remain deferred.

---

## A. Document-control row (proposed)

Add under TRD §1.1 change log (version stays 1.3 / Approved until you say otherwise):

| Version | Date | Change |
|---|---|---|
| 1.3 (Phase 0 spike dispositions) | 2026-12-17 | Owner-directed technical dispositions from Day-1 spikes S-07 and S-09 (documentation only until applied). (1) Image sanitiser decode path: untagged surface before re-encode (S-07 Variant B); S-07 outcome remains Failed with that disposition. (2) SPA entry template: `__CP_NONCE__` may appear more than once; host replaces all with one per-response nonce; `__CP_LANG__` / `__CP_THEME__` remain exactly once; start-up still refuses missing tokens or unsubstituted `__CP_*`. (3) Leaflet 1.9.4: empty tile image is a same-origin asset via a pinned dependency patch; `img-src` still forbids `data:`. (4) leaflet.markercluster 2.0.0: ESM named imports, Default.css, Leaflet 1.9 typing cast. |

---

## B. Proposed wording changes (targets)

### B1. §15.4 Image pipeline (S07-B)

After the sentence that says Skia encoders are expected to write metadata-free
output, add:

> **Disposition (S-07, 2026-12-17).** Spike S-07 **Failed** when the decoded
> surface retained a colour space (encoder-written JPEG APP2 / PNG iCCP). The
> approved production path is **Variant B**: decode into an **untagged**
> surface, then re-encode JPEG (quality 90) or PNG. Wide-gamut colour shift
> remains accepted as already stated in this section. The spike outcome is not
> relabelled Passed.

### B2. §11.5 SPA entry page — nonce token multiplicity (S09-NONCE-MULTI)

Replace the “each token exactly once” rule for `__CP_NONCE__` only:

> The production `index.html` template contains `__CP_LANG__` and `__CP_THEME__`
> **exactly once** each. `__CP_NONCE__` **may appear more than once** (Angular
> copies the nonce onto every script, link and style that needs it). At start-up
> the host refuses to start if `__CP_LANG__` or `__CP_THEME__` is missing or
> repeated, if `__CP_NONCE__` is absent, or if after a dry-run substitution any
> `__CP_*` token would remain. Per response the host generates one nonce and
> replaces **all** `__CP_NONCE__` occurrences with that same value.

Align §30.4 step 2 with the same wording.

### B3. §11.5 / Leaflet empty image (S09-LEAFLET-DEP-PATCH)

Add under CSP / map notes:

> Leaflet 1.9.4 embeds a `data:` GIF for freed tile images. CivicPulse does
> **not** allow `data:` in `img-src`. The approved fix is a **pinned dependency
> patch** of Leaflet’s dist files so that empty-image URL is a same-origin path
> (for example `/assets/leaflet-empty.gif`). Runtime overrides of Leaflet
> private TileLayer methods are not used.

### B4. §4.1 / markercluster (S09-MC-ESM)

Correct the markercluster integration note:

> `leaflet.markercluster` **2.0.0** is an ES module: import
> `{ MarkerClusterGroup }` from `leaflet.markercluster`, include
> `leaflet.markercluster/dist/MarkerCluster.Default.css`, and cast the group to
> `Layer` when using `@types/leaflet` 1.9.x. Do not use
> `@types/leaflet.markercluster` 1.5.6 or `L.markerClusterGroup`.

### B5. §33.5 S-07 / S-09 pass criteria (honest outcomes)

- S-07: record **Failed** with disposition Variant B (untagged decode), not Passed.
- S-09: after re-run with nonce-multi host rules + Leaflet dep patch + MC ESM,
  record the **actual** re-run result (Passed only if CSP-violation listener is
  zero and nonce checks hold under the amended rules).

---

## C. Owner action

Reply **apply TRD amendments** (or send edits) when this draft is acceptable.
Until then `TRD.md` stays untouched.
