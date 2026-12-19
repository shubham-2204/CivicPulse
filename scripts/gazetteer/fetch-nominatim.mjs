// Geocodes every candidate in curation.json through the public Nominatim service and
// caches the answers in sources/nominatim.json. The Nominatim usage policy allows at
// most one request per second with an identifying User-Agent; this script is run by
// hand only when the curation list changes. Already-cached names are not requested again.
import { readFile, writeFile, mkdir } from 'node:fs/promises';
import { existsSync } from 'node:fs';
import { dirname, join } from 'node:path';
import { fileURLToPath } from 'node:url';

const here = dirname(fileURLToPath(import.meta.url));
const cachePath = join(here, 'sources', 'nominatim.json');
const userAgent = 'CivicPulse/1.0 (learning project, localhost gazetteer research)';
const viewbox = '75.60,27.08,76.00,26.70';

const curation = JSON.parse(await readFile(join(here, 'curation.json'), 'utf8'));
await mkdir(join(here, 'sources'), { recursive: true });
const cache = existsSync(cachePath) ? JSON.parse(await readFile(cachePath, 'utf8')) : { results: {} };

const sleep = (ms) => new Promise((resolve) => setTimeout(resolve, ms));

for (const candidate of curation.candidates) {
  const name = candidate.query ?? candidate.nameEn;
  if (cache.results[name]) {
    continue;
  }
  const url =
    'https://nominatim.openstreetmap.org/search?format=jsonv2&limit=3&namedetails=1&countrycodes=in&bounded=1' +
    `&viewbox=${viewbox}&q=${encodeURIComponent(`${name}, Jaipur, Rajasthan`)}`;
  const response = await fetch(url, { headers: { 'User-Agent': userAgent, Accept: 'application/json' } });
  if (!response.ok) {
    console.error(`HTTP ${response.status} for ${name}; stopping so the policy is respected.`);
    break;
  }
  const hits = await response.json();
  cache.results[name] = {
    retrievedAt: new Date().toISOString(),
    hits: hits.map((hit) => ({
      osm: `${hit.osm_type}/${hit.osm_id}`,
      category: `${hit.category}/${hit.type}`,
      addresstype: hit.addresstype,
      name: hit.name,
      nameHi: hit.namedetails?.['name:hi'] ?? null,
      displayName: hit.display_name,
      lat: Number(hit.lat),
      lon: Number(hit.lon),
    })),
  };
  console.log(`${name}: ${hits.length ? `${hits[0].category}/${hits[0].type} ${hits[0].lat},${hits[0].lon}` : 'no hit'}`);
  await writeFile(cachePath, JSON.stringify(cache, null, 2) + '\n', 'utf8');
  await sleep(1100);
}
