import {
  afterNextRender,
  ChangeDetectionStrategy,
  Component,
  effect,
  ElementRef,
  inject,
  input,
  OnDestroy,
  output,
  viewChild,
} from '@angular/core';
import type { LatLngExpression, Map as LeafletMap, Marker, TileLayer } from 'leaflet';
import { SessionService } from '../../core/session.service';
import { loadLeaflet, type LeafletModule } from './leaflet-loader';
import type { MapCoordinates } from './map-types';

export type CivicMapMode = 'display' | 'picker';

/** C-35 Leaflet map wrapper — feature code never imports Leaflet directly. */
@Component({
  selector: 'cp-civic-map',
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div
      class="cp-civic-map"
      role="region"
      [attr.aria-label]="ariaLabel()"
      #host
    ></div>
  `,
  styles: `
    :host {
      display: block;
      width: 100%;
      min-height: 16rem;
    }
    .cp-civic-map {
      width: 100%;
      height: 100%;
      min-height: 16rem;
      border: var(--cp-border-width-1) solid var(--cp-color-border-subtle);
      border-radius: var(--cp-radius-md);
      overflow: hidden;
      background: var(--cp-color-bg-sunken);
    }
  `,
})
export class CivicMapComponent implements OnDestroy {
  private readonly session = inject(SessionService);
  private readonly host = viewChild.required<ElementRef<HTMLElement>>('host');

  readonly mode = input<CivicMapMode>('display');
  readonly pin = input<MapCoordinates | null>(null);
  readonly centre = input<MapCoordinates | null>(null);
  readonly zoom = input(13);
  readonly layer = input<'street' | 'satellite'>('street');
  readonly ariaLabel = input('Map');
  readonly pinChange = output<MapCoordinates>();

  private map: LeafletMap | null = null;
  private marker: Marker | null = null;
  private tile: TileLayer | null = null;
  private L: LeafletModule | null = null;
  private destroyed = false;
  private ready = false;

  constructor() {
    afterNextRender(() => {
      void this.boot();
    });

    effect(() => {
      const coords = this.pin();
      if (!this.ready || !coords) {
        return;
      }
      this.placeMarker(coords, { draggable: this.mode() === 'picker' });
      this.map?.setView([coords.lat, coords.lon], this.map.getZoom());
    });
  }

  ngOnDestroy(): void {
    this.destroyed = true;
    this.map?.remove();
    this.map = null;
  }

  /** Move or create the pin programmatically (device location / typed coordinates). */
  async setPin(coords: MapCoordinates, pan = true): Promise<void> {
    await this.ensureMap();
    if (!this.L || !this.map) {
      return;
    }
    this.placeMarker(coords, { draggable: this.mode() === 'picker' });
    if (pan) {
      this.map.setView([coords.lat, coords.lon], this.map.getZoom());
    }
  }

  private async boot(): Promise<void> {
    await this.ensureMap();
    this.ready = true;
    const initial = this.pin() ?? this.centre() ?? this.session.city()?.centre ?? null;
    if (initial && this.mode() === 'picker') {
      this.placeMarker(initial, { draggable: true });
    } else if (initial && this.pin()) {
      this.placeMarker(initial, { draggable: false });
    }
  }

  private async ensureMap(): Promise<void> {
    if (this.map || this.destroyed) {
      return;
    }
    this.L = await loadLeaflet();
    if (this.destroyed) {
      return;
    }
    const maps = this.session.maps();
    const city = this.session.city();
    const layerCfg = this.layer() === 'satellite' ? maps?.satellite : maps?.street;
    const centre = this.centre() ?? this.pin() ?? city?.centre ?? { lat: 26.9124, lon: 75.7873 };

    this.map = this.L.map(this.host().nativeElement, {
      center: [centre.lat, centre.lon] as LatLngExpression,
      zoom: this.zoom(),
      zoomControl: true,
    });

    if (layerCfg) {
      this.tile = this.L.tileLayer(layerCfg.urlTemplate, {
        attribution: layerCfg.attribution,
        maxZoom: layerCfg.maxZoom,
        // Prefer same-origin empty tile if the dist patch left a data: URL.
        errorTileUrl: '/assets/leaflet-empty.gif',
      });
      this.tile.addTo(this.map);
    }

    if (this.mode() === 'picker') {
      this.map.on('click', (event: { latlng: { lat: number; lng: number } }) => {
        const next = { lat: event.latlng.lat, lon: event.latlng.lng };
        this.placeMarker(next, { draggable: true });
        this.pinChange.emit(next);
      });
    }
  }

  private placeMarker(coords: MapCoordinates, options: { draggable: boolean }): void {
    if (!this.L || !this.map) {
      return;
    }
    if (this.marker) {
      this.marker.setLatLng([coords.lat, coords.lon]);
      if (options.draggable) {
        this.marker.dragging?.enable();
      } else {
        this.marker.dragging?.disable();
      }
      return;
    }
    this.marker = this.L.marker([coords.lat, coords.lon], {
      draggable: options.draggable,
      keyboard: true,
      title: 'Selected location',
    }).addTo(this.map);

    if (options.draggable) {
      this.marker.on('dragend', () => {
        const latLng = this.marker?.getLatLng();
        if (!latLng) {
          return;
        }
        this.pinChange.emit({ lat: latLng.lat, lon: latLng.lng });
      });
    }
  }
}
