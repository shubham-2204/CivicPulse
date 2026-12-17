import { resolveSafePath } from './safe-path';

describe('resolveSafePath (IMP-088)', () => {
  it.each([
    [null, '/'],
    [undefined, '/'],
    ['', '/'],
    ['   ', '/'],
    ['/community', '/community'],
    ['//evil.example', '/'],
    ['https://evil.example', '/'],
    ['relative', '/'],
    ['/ok\\x', '/'],
    ['/has:colon', '/'],
    ['/' + 'a'.repeat(201), '/'],
  ])('resolves %p to %p', (input, expected) => {
    expect(resolveSafePath(input as string | null | undefined)).toBe(expected);
  });
});
