import { readFileSync } from 'node:fs';
import { join } from 'node:path';

describe('responsive layout utilities (IMP-100)', () => {
  const css = readFileSync(join(process.cwd(), 'src/styles/layout.css'), 'utf8');

  it('defines container width classes from DESIGN §15', () => {
    expect(css).toContain('.cp-container');
    expect(css).toContain('.cp-container--wide');
    expect(css).toContain('.cp-container--form');
    expect(css).toContain('.cp-container--auth');
    expect(css).toContain('overflow-wrap: anywhere');
    expect(css).toContain('@container cp-page');
    expect(css).toContain('.cp-tile-grid');
    expect(css).toContain('.cp-map-frame');
  });
});
