import { existsSync, readFileSync } from 'node:fs';
import { dirname, join } from 'node:path';

/**
 * Loads a golden JSON snapshot from contracts/golden (shared with integration tests).
 * Unit-test helper only — excluded from the browser app tsconfig.
 */
export function loadGoldenJson<T>(snapshotName: string): T {
  const fileName = snapshotName.endsWith('.json') ? snapshotName : `${snapshotName}.json`;
  const path = join(findGoldenDirectory(), fileName);
  return JSON.parse(readFileSync(path, 'utf8')) as T;
}

function findGoldenDirectory(): string {
  let directory = process.cwd();
  for (let i = 0; i < 12; i++) {
    const candidate = join(directory, 'contracts', 'golden');
    if (
      existsSync(join(directory, 'global.json')) &&
      existsSync(join(candidate, 'health.get.json'))
    ) {
      return candidate;
    }

    const parent = dirname(directory);
    if (parent === directory) {
      break;
    }
    directory = parent;
  }

  throw new Error('contracts/golden was not found above process.cwd() (looked for global.json).');
}
