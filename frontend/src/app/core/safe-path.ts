/** Same-site relative path guard (mirrors backend SafePath / NFR-SEC-12). */
export function resolveSafePath(candidate: string | null | undefined): string {
  if (candidate == null || candidate.trim().length === 0) {
    return '/';
  }

  const path = candidate.trim();
  if (path.length > 200) {
    return '/';
  }

  if (!path.startsWith('/') || path.startsWith('//')) {
    return '/';
  }

  for (const ch of path) {
    if (ch === '\\' || ch === ':' || ch.charCodeAt(0) < 32) {
      return '/';
    }
  }

  return path;
}
