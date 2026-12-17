import { readFileSync, writeFileSync } from 'node:fs';
import { dirname, join } from 'node:path';
import { fileURLToPath } from 'node:url';

const root = join(dirname(fileURLToPath(import.meta.url)), '..');
const from = 'data:image/gif;base64,R0lGODlhAQABAAD/ACwAAAAAAQABAAACADs=';
const to = '/assets/leaflet-empty.gif';
const files = [
  'node_modules/leaflet/dist/leaflet.js',
  'node_modules/leaflet/dist/leaflet-src.js',
  'node_modules/leaflet/dist/leaflet-src.esm.js',
];

for (const relative of files) {
  const path = join(root, relative);
  let text;
  try {
    text = readFileSync(path, 'utf8');
  } catch {
    console.warn(`leaflet patch skipped (missing): ${relative}`);
    continue;
  }
  if (!text.includes(from)) {
    if (text.includes(to)) {
      console.log(`leaflet patch already applied: ${relative}`);
    } else {
      console.warn(`leaflet patch pattern not found: ${relative}`);
    }
    continue;
  }
  writeFileSync(path, text.split(from).join(to), 'utf8');
  console.log(`leaflet patch applied: ${relative}`);
}
