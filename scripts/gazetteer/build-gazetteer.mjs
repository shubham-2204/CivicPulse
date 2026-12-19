// Builds backend/src/CivicPulse.Api/Config/jaipur-places.json and docs/gazetteer/JAIPUR_GAZETTEER_SOURCES.md
// from curation.json and the cached source snapshots in sources/. Runs offline and is deterministic:
// the same inputs always produce byte-identical outputs. Fails (exit code 1) on any data problem.
import { readFile, writeFile, mkdir } from 'node:fs/promises';
import { dirname, join } from 'node:path';
import { fileURLToPath } from 'node:url';

const here = dirname(fileURLToPath(import.meta.url));
const root = join(here, '..', '..');
const outputPath = join(root, 'backend', 'src', 'CivicPulse.Api', 'Config', 'jaipur-places.json');
const reportPath = join(root, 'docs', 'gazetteer', 'JAIPUR_GAZETTEER_SOURCES.md');

const BUILT_ON = '2026-12-19';
const CROSS_CHECK_METRES = 1500;
const MIN_SEPARATION_METRES = 100;
const BOUNDS = { minLat: 26.7, maxLat: 27.1, minLon: 75.55, maxLon: 76.05 };
// The pincode directory repeats this pair for many unrelated offices; it is not a real location.
const OGD_PLACEHOLDER = { lat: 26.91925, lon: 75.7196389 };

const readJson = async (path) => JSON.parse(await readFile(path, 'utf8'));
const curation = await readJson(join(here, 'curation.json'));
const nominatim = await readJson(join(here, 'sources', 'nominatim.json'));
const osm = await readJson(join(here, 'sources', 'osm-places.json'));
const wikidata = await readJson(join(here, 'sources', 'wikidata.json'));
const ogd = await readJson(join(here, 'sources', 'ogd-pincode.json'));

const problems = [];
const fold = (text) => (text ?? '').normalize('NFC').replace(/[^\p{L}\p{N}]/gu, '').toLowerCase();
const stripOffice = (name) =>
  name.replace(/\(.*?\)/g, '').replace(/\b(S\.?O\.?|B\.?O\.?|H\.?O\.?|SO|BO|HO)\b\.?/g, '').replace(/,?\s*jaipur$/i, '').trim();
const stripOsm = (name) => name.replace(/,\s*jaipur$/i, '').trim();

function metres(a, b) {
  const rad = (x) => (x * Math.PI) / 180;
  const dLat = rad(b.lat - a.lat);
  const dLon = rad(b.lon - a.lon);
  const h = Math.sin(dLat / 2) ** 2 + Math.cos(rad(a.lat)) * Math.cos(rad(b.lat)) * Math.sin(dLon / 2) ** 2;
  return 2 * 6371000 * Math.asin(Math.sqrt(h));
}

const inBounds = (p) => p.lat >= BOUNDS.minLat && p.lat <= BOUNDS.maxLat && p.lon >= BOUNDS.minLon && p.lon <= BOUNDS.maxLon;
const usableOgd = (o) =>
  o.lat !== null &&
  o.lon !== null &&
  inBounds(o) &&
  !(Math.abs(o.lat - OGD_PLACEHOLDER.lat) < 1e-4 && Math.abs(o.lon - OGD_PLACEHOLDER.lon) < 1e-4);

const PLACE_TYPES_WIKIDATA = new Set(['neighborhood', 'human settlement', 'village', 'administrative territorial entity']);

/** Every point the sources offer, with its family (independence is judged by family). */
const pool = [
  ...osm.places.map((p) => ({
    ref: `osm:${p.id}`, family: 'osm', names: [stripOsm(p.name), ...p.alt], nameHi: p.nameHi, lat: p.lat, lon: p.lon, isPlace: true, kind: `place=${p.place}`,
  })),
  ...wikidata.items.map((w) => ({
    ref: `wikidata:${w.id}`, family: 'wikidata', names: [w.label], nameHi: w.labelHi, lat: w.lat, lon: w.lon,
    isPlace: PLACE_TYPES_WIKIDATA.has(w.type), kind: w.type ?? 'item',
  })),
  ...ogd.offices.filter(usableOgd).map((o) => ({
    ref: `ogd-pincode:${o.office}`, family: 'ogd', names: [stripOffice(o.office)], nameHi: null, lat: o.lat, lon: o.lon, isPlace: false, kind: `post office ${o.pincode}`,
  })),
];

function resolvePrimary(candidate) {
  const use = candidate.use;
  if (!use) {
    const key = candidate.query ?? candidate.nameEn;
    const hit = nominatim.results[key]?.hits?.[0];
    if (!hit) {
      return null;
    }
    return {
      ref: `osm:${hit.osm}`, family: 'osm', lat: hit.lat, lon: hit.lon, nameHi: hit.category.startsWith('place/') ? hit.nameHi : null,
      isPlace: hit.category.startsWith('place/'), kind: hit.category, via: 'Nominatim',
    };
  }
  const [scheme, ...rest] = use.split(':');
  const id = rest.join(':');
  if (scheme === 'osm') {
    const p = osm.places.find((x) => x.id === id);
    return p && { ref: `osm:${p.id}`, family: 'osm', lat: p.lat, lon: p.lon, nameHi: p.nameHi, isPlace: true, kind: `place=${p.place}`, via: 'Overpass' };
  }
  if (scheme === 'wikidata') {
    const w = wikidata.items.find((x) => x.id === id);
    return w && { ref: `wikidata:${w.id}`, family: 'wikidata', lat: w.lat, lon: w.lon, nameHi: w.labelHi, isPlace: PLACE_TYPES_WIKIDATA.has(w.type), kind: w.type, via: 'Wikidata' };
  }
  if (scheme === 'ogd') {
    const o = ogd.offices.find((x) => x.office === id);
    if (o && !usableOgd(o)) {
      problems.push(`${candidate.nameEn}: pincode directory point for '${id}' is missing, out of bounds or a placeholder.`);
      return null;
    }
    return o && { ref: `ogd-pincode:${o.office}`, family: 'ogd', lat: o.lat, lon: o.lon, nameHi: null, isPlace: false, kind: `post office ${o.pincode}`, via: 'Pincode directory' };
  }
  return null;
}

const slug = (text) => text.toLowerCase().replace(/[^a-z0-9]+/g, '-').replace(/^-|-$/g, '');
const zoneCodes = new Set(curation.zones.map((z) => z.code));
const localities = [];
const rejected = [];

for (const candidate of curation.candidates) {
  if (!zoneCodes.has(candidate.zone)) {
    problems.push(`${candidate.nameEn}: unknown zone ${candidate.zone}.`);
    continue;
  }
  if (candidate.rejected) {
    rejected.push(candidate);
    continue;
  }
  const primary = resolvePrimary(candidate);
  if (!primary) {
    problems.push(`${candidate.nameEn}: no coordinate from '${candidate.use ?? 'nominatim'}'.`);
    continue;
  }
  if (!inBounds(primary)) {
    problems.push(`${candidate.nameEn}: ${primary.lat},${primary.lon} is outside the Jaipur bounds.`);
  }

  const wanted = new Set([candidate.nameEn, ...candidate.aliases].map(fold));
  const explicit = new Set(candidate.crossCheck ?? []);
  const confirmations = pool
    .filter((p) => p.family !== primary.family)
    .filter((p) => explicit.has(p.ref) || p.names.some((n) => wanted.has(fold(n))))
    .map((p) => ({ ...p, distance: Math.round(metres(primary, p)) }))
    .filter((p) => p.distance <= CROSS_CHECK_METRES)
    .sort((a, b) => a.distance - b.distance);

  const coordinateQuality = confirmations.length > 0 ? 'CROSS_CHECKED' : primary.isPlace ? 'SOURCED' : 'APPROXIMATE';

  const hindiForms = [primary.nameHi, ...pool.filter((p) => p.nameHi && p.names.some((n) => wanted.has(fold(n))) && metres(primary, p) <= CROSS_CHECK_METRES).map((p) => p.nameHi)]
    .filter(Boolean);
  const nameHiQuality = hindiForms.some((h) => fold(h) === fold(candidate.hi)) ? 'CROSS_CHECKED' : 'EDITORIAL';

  localities.push({
    code: slug(candidate.nameEn),
    nameEn: candidate.nameEn,
    nameHi: candidate.hi,
    zoneCode: candidate.zone,
    lat: Number(primary.lat.toFixed(5)),
    lon: Number(primary.lon.toFixed(5)),
    aliases: candidate.aliases,
    coordinateQuality,
    coordinateSource: primary.ref,
    crossCheckedBy: confirmations.map((c) => c.ref),
    nameHiQuality,
    zoneAssignment: 'INFERRED',
    _report: { via: primary.via, kind: primary.kind, confirmations, hindiForms },
  });
}

// Integrity checks that mirror the start-up validation plus data-quality rules for this dataset.
const seenCodes = new Set();
const seenNames = new Map();
for (const l of localities) {
  if (seenCodes.has(l.code)) problems.push(`duplicate locality code ${l.code}.`);
  seenCodes.add(l.code);
  for (const name of [l.nameEn, ...l.aliases]) {
    const key = fold(name);
    if (seenNames.has(key) && seenNames.get(key) !== l.code) {
      problems.push(`name or alias '${name}' is used by both ${seenNames.get(key)} and ${l.code}.`);
    }
    seenNames.set(key, l.code);
  }
}
for (let i = 0; i < localities.length; i++) {
  for (let j = i + 1; j < localities.length; j++) {
    const d = metres(localities[i], localities[j]);
    if (d < MIN_SEPARATION_METRES) {
      problems.push(`${localities[i].code} and ${localities[j].code} are only ${Math.round(d)} m apart.`);
    }
  }
}
for (const zone of curation.zones) {
  const count = localities.filter((l) => l.zoneCode === zone.code).length;
  if (count !== zone.target) problems.push(`zone ${zone.code} has ${count} localities; the product model needs ${zone.target}.`);
}

if (problems.length) {
  console.error(problems.join('\n'));
  process.exit(1);
}

const sources = [
  { id: 'osm', name: 'OpenStreetMap (Nominatim search API and Overpass API)', url: 'https://www.openstreetmap.org/copyright', retrievedOn: BUILT_ON, licence: 'Open Database License (ODbL) 1.0', attribution: '© OpenStreetMap contributors' },
  { id: 'wikidata', name: 'Wikidata Query Service', url: 'https://query.wikidata.org/', retrievedOn: BUILT_ON, licence: 'CC0 1.0', attribution: 'Wikidata' },
  { id: 'ogd-pincode', name: 'All India Pincode Directory (Department of Posts) on the Open Government Data Platform India', url: 'https://www.data.gov.in/', retrievedOn: BUILT_ON, licence: 'Government Open Data License – India', attribution: 'Department of Posts, Government of India, via data.gov.in' },
  { id: 'editorial', name: 'CivicPulse editorial curation (scripts/gazetteer/curation.json)', url: null, retrievedOn: BUILT_ON, licence: 'CivicPulse project', attribution: null },
];

const document = {
  meta: {
    name: 'CivicPulse Jaipur demo gazetteer',
    builtOn: BUILT_ON,
    status: 'DEMO_REFERENCE_DATA',
    notice: 'Locality names and points are collected from public sources for a localhost demo. Zones follow the CivicPulse product model (12 zones); zone membership is an editorial, inferred mapping and not an official municipal boundary. Not verified by any government authority.',
    coordinateQualityValues: {
      CROSS_CHECKED: 'Point from one source family confirmed by a point of the same name from an independent family within 1,500 m.',
      SOURCED: 'Point of a place feature (suburb, neighbourhood, locality, quarter or village) from one public source.',
      APPROXIMATE: 'Representative point of a road, landmark, station or post office standing in for the locality.',
      INFERRED: 'Editorial placement without a source point (none in this build).',
    },
    sources: sources,
  },
  city: { name: 'Jaipur', nameHi: 'जयपुर', centre: { lat: 26.9124, lon: 75.7873 }, zoneRadiusMeters: 4500, localityRadiusMeters: 2000 },
  zones: curation.zones.map((z) => ({ code: z.code, nameEn: z.nameEn, nameHi: z.nameHi })),
  localities: localities.map(({ _report, ...rest }) => rest),
};

await mkdir(dirname(outputPath), { recursive: true });
await writeFile(outputPath, JSON.stringify(document, null, 2) + '\n', 'utf8');

// ---- Source report -------------------------------------------------------------------------
const count = (pred) => localities.filter(pred).length;
const zoneName = new Map(curation.zones.map((z) => [z.code, z.nameEn]));
const lines = [];
lines.push('# Jaipur gazetteer: data sources and provenance');
lines.push('');
lines.push(`Generated by \`scripts/gazetteer/build-gazetteer.mjs\` on ${BUILT_ON}. Do not edit by hand; change \`curation.json\` and rebuild.`);
lines.push('');
lines.push('## Status');
lines.push('');
lines.push('This is **demo reference data** for a localhost application. It is collected from public sources and is **not** verified by any government authority. Locality names and points come from the sources below. The 12 zones are the CivicPulse product model (PRD Appendix B); which zone a locality belongs to is an **editorial, inferred** mapping and does **not** describe an official municipal boundary. Since 10 November 2025 the official structure is one Jaipur Municipal Corporation with 13 zones and 150 wards (TRD §33.7); that structure is not used here.');
lines.push('');
lines.push(`Totals: ${curation.zones.length} zones, ${localities.length} localities. Coordinates: ${count((l) => l.coordinateQuality === 'CROSS_CHECKED')} cross-checked, ${count((l) => l.coordinateQuality === 'SOURCED')} sourced, ${count((l) => l.coordinateQuality === 'APPROXIMATE')} approximate, ${count((l) => l.coordinateQuality === 'INFERRED')} inferred. Hindi names: ${count((l) => l.nameHiQuality === 'CROSS_CHECKED')} cross-checked against OpenStreetMap or Wikidata, ${count((l) => l.nameHiQuality === 'EDITORIAL')} editorial Devanagari renderings. Zone membership: ${localities.length} inferred.`);
lines.push('');
lines.push('## Sources');
lines.push('');
lines.push('| Source | URL | Retrieved | Information collected | Licence and attribution | Known limitations |');
lines.push('|---|---|---|---|---|---|');
lines.push(`| OpenStreetMap through the Nominatim search API | https://nominatim.openstreetmap.org/ | ${BUILT_ON} | One search per candidate name ("<name>, Jaipur, Rajasthan", bounded to the Jaipur area): matched feature, type, point, Hindi name when tagged | ODbL 1.0, © OpenStreetMap contributors | Many Jaipur localities are mapped only as roads, stations or points of interest, so the point is often a stand-in (APPROXIMATE). Some names matched the wrong feature; those were rejected (see below). Requests were made one per second with an identifying User-Agent, as the usage policy requires. |`);
lines.push(`| OpenStreetMap through the Overpass API | https://overpass-api.de/ | ${BUILT_ON} (database state ${osm.osmBase}) | ${osm.places.length} named place nodes (suburb, neighbourhood, quarter, locality, village, hamlet) in the Jaipur area, with Hindi names when tagged | ODbL 1.0, © OpenStreetMap contributors | Coverage is uneven: dense in some western colonies, missing for several well-known areas. Only ${osm.places.filter((p) => p.nameHi).length} nodes carry a Hindi name, and some Hindi tags contain typing errors. |`);
lines.push(`| Wikidata Query Service | https://query.wikidata.org/ | ${BUILT_ON} | ${wikidata.items.length} items with coordinates in or around Jaipur (neighbourhoods, settlements, city gates, landmarks), English and Hindi labels | CC0 1.0 | Few neighbourhood items exist; most items are landmarks. |`);
lines.push(`| All India Pincode Directory (Department of Posts) on the Open Government Data Platform India | https://www.data.gov.in/ (API resource 5c2f62fe-5afa-4119-a499-fec9d604d5bd) | ${BUILT_ON} | ${ogd.offices.length} Jaipur district post offices: office name, pincode, division, point | Government Open Data License – India; attribution: Department of Posts, Government of India | An official dataset for post offices, not for localities. Many points are wrong or repeated placeholders (for example one pair is reused for unrelated offices); those are ignored automatically. Read with the public sample key (10 records per request). |`);
lines.push(`| CivicPulse editorial curation | \`scripts/gazetteer/curation.json\` | ${BUILT_ON} | Choice of localities, zone membership, aliases and spelling variants, Devanagari renderings | – | Zone membership is inferred from geography, not from official boundaries. Editorial Hindi names follow common usage but are not checked against an official register. |`);
lines.push('');
lines.push('## Classification rules');
lines.push('');
lines.push('- **CROSS_CHECKED**: the point of one source family (OpenStreetMap, Wikidata or the pincode directory) is confirmed by a point with the same name or alias from an independent family within 1,500 m.');
lines.push('- **SOURCED**: a point of a place feature from one public source, without an independent confirmation.');
lines.push('- **APPROXIMATE**: a point of a road, landmark, station, gate or post office that stands in for the locality.');
lines.push('- **INFERRED**: an editorial point without a source. None in this build.');
lines.push('- Hindi **CROSS_CHECKED**: the editorial Devanagari name folds to the same letters as a Hindi name in OpenStreetMap or Wikidata for that place; otherwise **EDITORIAL**.');
lines.push('- Zone membership is always **INFERRED**.');
lines.push('');
lines.push('## Localities');
lines.push('');
lines.push('| Zone | Code | English | Hindi (quality) | Point | Coordinate quality | Source | Confirmed by | Aliases |');
lines.push('|---|---|---|---|---|---|---|---|---|');
for (const l of localities) {
  const conf = l._report.confirmations.map((c) => `${c.ref} (${c.distance} m)`).join('; ') || '–';
  lines.push(`| ${zoneName.get(l.zoneCode)} | \`${l.code}\` | ${l.nameEn} | ${l.nameHi} (${l.nameHiQuality}) | ${l.lat}, ${l.lon} | ${l.coordinateQuality} | ${l.coordinateSource} — ${l._report.via}, ${l._report.kind} | ${conf} | ${l.aliases.join(', ') || '–'} |`);
}
lines.push('');
lines.push('## Candidates not used');
lines.push('');
lines.push('| Zone | Name | Reason |');
lines.push('|---|---|---|');
for (const r of rejected) {
  lines.push(`| ${zoneName.get(r.zone)} | ${r.nameEn} | ${r.rejected} |`);
}
lines.push('');
lines.push('## Known limitations');
lines.push('');
lines.push('- Zone membership is editorial. A complaint pin is assigned to the zone of its nearest listed locality within 4,500 m (TRD §16.1); near zone edges this can differ from any official ward or zone.');
lines.push('- APPROXIMATE points stand in for the whole locality; the nearest-locality rule can therefore pick a neighbouring locality for pins close to a boundary.');
lines.push('- Editorial Hindi names have not been checked against an official register.');
lines.push('- Some Wikidata coordinates were themselves copied from OpenStreetMap, so a Wikidata confirmation of an OpenStreetMap point is weaker evidence than a pincode-directory confirmation.');
lines.push('- The data reflects the sources on the retrieval date; places renamed or remapped later are not reflected until the build is re-run.');
lines.push('- Data © OpenStreetMap contributors is available under the ODbL 1.0; this attribution must stay with the file and with any copy of it.');
lines.push('');
lines.push('## Reproducing');
lines.push('');
lines.push('1. `node scripts/gazetteer/fetch-nominatim.mjs` — only when `curation.json` gains a new name; already-cached names are not requested again.');
lines.push('2. `node scripts/gazetteer/build-gazetteer.mjs` — offline; rewrites the gazetteer file and this report. Running it twice produces identical files.');
lines.push('');

await mkdir(dirname(reportPath), { recursive: true });
await writeFile(reportPath, lines.join('\n'), 'utf8');
console.log(`Wrote ${localities.length} localities in ${curation.zones.length} zones.`);
console.log(`Coordinates: ${count((l) => l.coordinateQuality === 'CROSS_CHECKED')} cross-checked, ${count((l) => l.coordinateQuality === 'SOURCED')} sourced, ${count((l) => l.coordinateQuality === 'APPROXIMATE')} approximate.`);
console.log(`Hindi: ${count((l) => l.nameHiQuality === 'CROSS_CHECKED')} cross-checked, ${count((l) => l.nameHiQuality === 'EDITORIAL')} editorial.`);
