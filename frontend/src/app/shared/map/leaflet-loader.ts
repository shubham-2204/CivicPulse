import type * as LeafletNS from 'leaflet';

export type LeafletModule = typeof LeafletNS;

let leafletPromise: Promise<LeafletModule> | null = null;

/** Loads Leaflet (+ CSS) once; call only from map screens (IMP-120). */
export function loadLeaflet(): Promise<LeafletModule> {
  if (!leafletPromise) {
    leafletPromise = Promise.all([import('leaflet'), import('leaflet/dist/leaflet.css')]).then(
      ([mod]) => {
        const L = ((mod as { default?: LeafletModule }).default ?? mod) as LeafletModule;
        // Same-origin marker images (no CDN; TRD §11.5 / NFR-SEC-07).
        L.Icon.Default.mergeOptions({
          iconRetinaUrl: '/assets/leaflet/marker-icon-2x.png',
          iconUrl: '/assets/leaflet/marker-icon.png',
          shadowUrl: '/assets/leaflet/marker-shadow.png',
        });
        return L;
      },
    );
  }
  return leafletPromise;
}

/** Test seam: replace the loader without touching Leaflet from feature code. */
export function setLeafletLoaderForTests(loader: (() => Promise<LeafletModule>) | null): void {
  leafletPromise = null;
  if (loader) {
    leafletPromise = loader();
  }
}

export async function loadMarkerCluster(): Promise<{
  MarkerClusterGroup: new (...args: unknown[]) => LeafletNS.Layer;
}> {
  await import('leaflet.markercluster/dist/MarkerCluster.css');
  await import('leaflet.markercluster/dist/MarkerCluster.Default.css');
  const mod = await import('leaflet.markercluster');
  const Group = (
    mod as {
      MarkerClusterGroup?: new (...args: unknown[]) => LeafletNS.Layer;
      default?: { MarkerClusterGroup: new (...args: unknown[]) => LeafletNS.Layer };
    }
  ).MarkerClusterGroup ?? (mod as { default?: { MarkerClusterGroup: new (...args: unknown[]) => LeafletNS.Layer } })
    .default?.MarkerClusterGroup;

  if (!Group) {
    throw new Error('MarkerClusterGroup unavailable');
  }
  return { MarkerClusterGroup: Group };
}
