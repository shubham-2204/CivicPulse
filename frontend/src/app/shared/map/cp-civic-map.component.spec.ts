import { provideZonelessChangeDetection, signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { SessionService } from '../../core/session/session.service';
import { provideTestTransloco } from '../../../testing/transloco-testing';
import { CivicMapComponent } from './cp-civic-map.component';
import { setLeafletLoaderForTests, type LeafletModule } from './leaflet-loader';

describe('CivicMapComponent (IMP-120)', () => {
  afterEach(() => {
    setLeafletLoaderForTests(null);
  });

  it('boots a stubbed Leaflet map without importing Leaflet in the test', async () => {
    const added: unknown[] = [];
    const map = {
      on: vi.fn(),
      remove: vi.fn(),
      setView: vi.fn(),
      getZoom: () => 13,
    };
    const marker = {
      setLatLng: vi.fn(),
      on: vi.fn(),
      dragging: { enable: vi.fn(), disable: vi.fn() },
      getLatLng: () => ({ lat: 26.9, lng: 75.8 }),
      addTo: vi.fn(function addTo(this: unknown) {
        return this;
      }),
    };

    const stub = {
      map: vi.fn(() => map),
      tileLayer: vi.fn(() => ({
        on: vi.fn(),
        addTo: (target: unknown) => {
          added.push(target);
          return {};
        },
      })),
      marker: vi.fn(() => marker),
    } as unknown as LeafletModule;

    setLeafletLoaderForTests(async () => stub);

    TestBed.configureTestingModule({
      imports: [CivicMapComponent],
      providers: [
        provideZonelessChangeDetection(),
        provideTestTransloco({
          map: {
            street: 'Street',
            satellite: 'Satellite',
            layer: 'Map layer',
            tilesFailed: 'fail',
          },
        }),
        {
          provide: SessionService,
          useValue: {
            maps: signal({
              street: {
                urlTemplate: 'https://tiles.example/{z}/{x}/{y}.png',
                attribution: 'Test',
                maxZoom: 19,
              },
              satellite: {
                urlTemplate: 'https://sat.example/{z}/{x}/{y}.png',
                attribution: 'Sat',
                maxZoom: 18,
              },
            }),
            city: signal({ name: 'Jaipur', centre: { lat: 26.9, lon: 75.8 }, defaultRadiusKm: 2 }),
          },
        },
      ],
    });

    const fixture = TestBed.createComponent(CivicMapComponent);
    fixture.componentRef.setInput('mode', 'picker');
    fixture.componentRef.setInput('pin', { lat: 26.9, lon: 75.8 });
    fixture.detectChanges();
    await fixture.whenStable();
    await new Promise((r) => setTimeout(r, 0));

    expect(stub.map).toHaveBeenCalled();
    expect(stub.tileLayer).toHaveBeenCalled();
    expect(added.length).toBeGreaterThan(0);
  });
});
