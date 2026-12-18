import type * as LeafletNS from 'leaflet';

export type LeafletModule = typeof LeafletNS;

let leafletPromise: Promise<LeafletModule> | null = null;
let clusterPromise: Promise<{
  MarkerClusterGroup: new (...args: unknown[]) => LeafletNS.Layer;
}> | null = null;
let clusterLoaderOverride:
  | (() => Promise<{
      MarkerClusterGroup: new (...args: unknown[]) => LeafletNS.Layer;
    }>)
  | null = null;
const loadedStyles = new Set<string>();

function ensureStylesheet(href: string): void {
  if (loadedStyles.has(href) || typeof document === 'undefined') {
    return;
  }
  loadedStyles.add(href);
  const link = document.createElement('link');
  link.rel = 'stylesheet';
  link.href = href;
  document.head.appendChild(link);
}

/** Loads Leaflet (+ CSS) once; call only from map screens (IMP-120). */
export function loadLeaflet(): Promise<LeafletModule> {
  if (!leafletPromise) {
    ensureStylesheet('/assets/leaflet/leaflet.css');
    leafletPromise = import('leaflet').then((mod) => {
      const L = ((mod as { default?: LeafletModule }).default ?? mod) as LeafletModule;
      L.Icon.Default.mergeOptions({
        iconRetinaUrl: '/assets/leaflet/marker-icon-2x.png',
        iconUrl: '/assets/leaflet/marker-icon.png',
        shadowUrl: '/assets/leaflet/marker-shadow.png',
      });
      // leaflet.markercluster 2.0.0 reads the Leaflet namespace from globalThis.L.
      (globalThis as { L?: LeafletModule }).L = L;
      return L;
    });
  }
  return leafletPromise;
}

/** Test seam: replace the loader without touching Leaflet from feature code. */
export function setLeafletLoaderForTests(loader: (() => Promise<LeafletModule>) | null): void {
  leafletPromise = null;
  clusterPromise = null;
  if (loader) {
    leafletPromise = loader();
  }
}

/** Test seam for marker clustering. */
export function setMarkerClusterLoaderForTests(
  loader:
    | (() => Promise<{
        MarkerClusterGroup: new (...args: unknown[]) => LeafletNS.Layer;
      }>)
    | null,
): void {
  clusterLoaderOverride = loader;
  clusterPromise = null;
}

export async function loadMarkerCluster(): Promise<{
  MarkerClusterGroup: new (...args: unknown[]) => LeafletNS.Layer;
}> {
  if (clusterLoaderOverride) {
    return clusterLoaderOverride();
  }
  if (!clusterPromise) {
    clusterPromise = (async () => {
      await loadLeaflet();
      ensureStylesheet('/assets/leaflet/MarkerCluster.Default.css');
      const mod = await import('leaflet.markercluster');
      const Group =
        (mod as { MarkerClusterGroup?: new (...args: unknown[]) => LeafletNS.Layer })
          .MarkerClusterGroup ??
        (
          mod as {
            default?: { MarkerClusterGroup: new (...args: unknown[]) => LeafletNS.Layer };
          }
        ).default?.MarkerClusterGroup;

      if (!Group) {
        throw new Error('MarkerClusterGroup unavailable');
      }
      return { MarkerClusterGroup: Group };
    })();
  }
  return clusterPromise;
}
