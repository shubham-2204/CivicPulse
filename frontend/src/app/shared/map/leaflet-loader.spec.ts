import { loadLeaflet, type LeafletModule, setLeafletLoaderForTests } from './leaflet-loader';

const LEAFLET_STYLESHEET = 'link[href="/assets/leaflet/leaflet.css"]';

function setGlobalLeaflet(value: LeafletModule | undefined): void {
  if (value) {
    Reflect.set(globalThis, 'L', value);
  } else {
    Reflect.deleteProperty(globalThis, 'L');
  }
}

describe('loadLeaflet', () => {
  let originalGlobal: LeafletModule | undefined;
  let restoreLeaflet: () => void;

  beforeEach(async () => {
    originalGlobal = Reflect.get(globalThis, 'L');
    const leaflet = await import('leaflet');
    const defaultIcon = leaflet.Icon.Default;
    const originalImagePath = defaultIcon.imagePath;
    const originalImagePathOption = defaultIcon.prototype.options.imagePath;
    const originalRetina = leaflet.Browser.retina;
    restoreLeaflet = () => {
      defaultIcon.imagePath = originalImagePath;
      defaultIcon.mergeOptions({ imagePath: originalImagePathOption });
      Reflect.set(leaflet.Browser, 'retina', originalRetina);
    };
    setLeafletLoaderForTests(null);
  });

  afterEach(() => {
    setLeafletLoaderForTests(null);
    restoreLeaflet();
    setGlobalLeaflet(originalGlobal);
    document.querySelector(LEAFLET_STYLESHEET)?.remove();
  });

  it.each([
    { retina: false, iconFile: 'marker-icon.png' },
    { retina: true, iconFile: 'marker-icon-2x.png' },
  ])('resolves the default marker icon to $iconFile', async ({ retina, iconFile }) => {
    const L = await loadLeaflet();
    Reflect.set(L.Browser, 'retina', retina);

    const icon = new L.Icon.Default().createIcon();

    expect(icon.getAttribute('src')).toBe(`/assets/leaflet/${iconFile}`);
  });

  it('resolves the default marker shadow under /assets/leaflet/', async () => {
    const L = await loadLeaflet();

    const shadow = new L.Icon.Default().createShadow();

    expect(shadow.getAttribute('src')).toBe('/assets/leaflet/marker-shadow.png');
  });
});
