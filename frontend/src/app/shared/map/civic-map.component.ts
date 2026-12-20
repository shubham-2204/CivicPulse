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
  signal,
  viewChild,
} from '@angular/core';
import type { LatLngExpression, Map as LeafletMap, Marker, TileLayer } from 'leaflet';
import { TranslocoPipe, TranslocoService } from '@jsverse/transloco';
import { SessionService } from '../../core/session.service';
import { loadLeaflet, loadMarkerCluster, type LeafletModule } from './leaflet-loader';
import type { CivicMapMarker } from './community-map-types';
import type { MapCoordinates } from './map-types';

export type CivicMapMode = 'display' | 'picker';

interface ClusterLayer {
  addLayer: (layer: unknown) => void;
  clearLayers: () => void;
  addTo: (map: LeafletMap) => unknown;
}

/** C-35 Leaflet map wrapper — feature code never imports Leaflet directly. */
@Component({
  selector: 'cp-civic-map',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [TranslocoPipe],
  template: `
    <div class="cp-civic-map-wrap">
      @if (showLayerSwitch()) {
        <div class="cp-civic-map__layers" role="group" [attr.aria-label]="'map.layer' | transloco">
          <button
            type="button"
            class="cp-civic-map__layer"
            [attr.aria-pressed]="activeLayer() === 'street'"
            (click)="layerChange.emit('street')"
          >
            {{ 'map.street' | transloco }}
          </button>
          <button
            type="button"
            class="cp-civic-map__layer"
            [attr.aria-pressed]="activeLayer() === 'satellite'"
            (click)="layerChange.emit('satellite')"
          >
            {{ 'map.satellite' | transloco }}
          </button>
        </div>
      }
      <div class="cp-civic-map" role="region" [attr.aria-label]="ariaLabel()" #host></div>
      @if (tilesFailed()) {
        <p class="cp-civic-map__fail">{{ 'map.tilesFailed' | transloco }}</p>
      }
    </div>
  `,
  styles: `
    :host {
      display: block;
      width: 100%;
      min-height: 16rem;
      height: 100%;
    }
    .cp-civic-map-wrap {
      position: relative;
      /* Contain Leaflet's internal z-indexes (panes 400-700, controls 1000) below app overlays. */
      isolation: isolate;
      width: 100%;
      height: 100%;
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
    .cp-civic-map__layers {
      position: absolute;
      z-index: 500;
      inset-block-start: var(--cp-space-2);
      inset-inline-end: var(--cp-space-2);
      display: flex;
      background: var(--cp-color-bg-surface);
      border: var(--cp-border-width-1) solid var(--cp-color-border-subtle);
      border-radius: var(--cp-radius-md);
      overflow: hidden;
    }
    .cp-civic-map__layer {
      min-height: var(--cp-touch-target);
      min-width: var(--cp-touch-target);
      padding: 0 var(--cp-space-3);
      border: 0;
      background: transparent;
      color: var(--cp-color-text-primary);
      font: inherit;
    }
    .cp-civic-map__layer[aria-pressed='true'] {
      background: var(--cp-color-primary-subtle, var(--cp-color-bg-sunken));
      font-weight: var(--cp-font-weight-semibold);
    }
    .cp-civic-map__fail {
      margin: var(--cp-space-2) 0 0;
      color: var(--cp-color-text-muted);
      font-size: var(--cp-font-size-caption);
    }
  `,
})
export class CivicMapComponent implements OnDestroy {
  private readonly session = inject(SessionService);
  private readonly transloco = inject(TranslocoService);
  private readonly host = viewChild.required<ElementRef<HTMLElement>>('host');

  readonly mode = input<CivicMapMode>('display');
  readonly pin = input<MapCoordinates | null>(null);
  readonly centre = input<MapCoordinates | null>(null);
  readonly zoom = input(13);
  readonly layer = input<'street' | 'satellite'>('street');
  readonly showLayerSwitch = input(false);
  readonly ariaLabel = input('Map');
  readonly markers = input<CivicMapMarker[]>([]);
  readonly selectedMarkerId = input<number | null>(null);
  readonly clustered = input(false);
  readonly pinChange = output<MapCoordinates>();
  readonly markerActivate = output<number>();
  readonly layerChange = output<'street' | 'satellite'>();

  readonly tilesFailed = signal(false);
  readonly activeLayer = signal<'street' | 'satellite'>('street');

  private map: LeafletMap | null = null;
  private marker: Marker | null = null;
  private tile: TileLayer | null = null;
  private cluster: ClusterLayer | null = null;
  private communityMarkers: Marker[] = [];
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

    effect(() => {
      const items = this.markers();
      const selected = this.selectedMarkerId();
      if (!this.ready) {
        return;
      }
      void this.renderCommunityMarkers(items, selected);
    });

    effect(() => {
      const layer = this.layer();
      this.activeLayer.set(layer);
      if (!this.ready) {
        return;
      }
      this.applyLayer(layer);
    });
  }

  ngOnDestroy(): void {
    this.destroyed = true;
    this.clearCommunityMarkers();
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
    this.activeLayer.set(this.layer());
    const initial = this.pin() ?? this.centre() ?? this.session.city()?.centre ?? null;
    if (initial && this.mode() === 'picker') {
      this.placeMarker(initial, { draggable: true });
    } else if (initial && this.pin()) {
      this.placeMarker(initial, { draggable: false });
    }
    await this.renderCommunityMarkers(this.markers(), this.selectedMarkerId());
    if (!this.pin() && this.centre()) {
      const centre = this.centre()!;
      this.map?.setView([centre.lat, centre.lon], this.zoom());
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
    const city = this.session.city();
    const centre = this.centre() ?? this.pin() ?? city?.centre ?? { lat: 26.9124, lon: 75.7873 };

    this.map = this.L.map(this.host().nativeElement, {
      center: [centre.lat, centre.lon] as LatLngExpression,
      zoom: this.zoom(),
      zoomControl: true,
    });

    this.applyLayer(this.layer());

    if (this.mode() === 'picker') {
      this.map.on('click', (event: { latlng: { lat: number; lng: number } }) => {
        const next = { lat: event.latlng.lat, lon: event.latlng.lng };
        this.placeMarker(next, { draggable: true });
        this.pinChange.emit(next);
      });
    }
  }

  private applyLayer(layer: 'street' | 'satellite'): void {
    if (!this.L || !this.map) {
      return;
    }
    const maps = this.session.maps();
    const layerCfg = layer === 'satellite' ? maps?.satellite : maps?.street;
    if (this.tile) {
      this.map.removeLayer(this.tile);
      this.tile = null;
    }
    if (!layerCfg) {
      return;
    }
    this.tile = this.L.tileLayer(layerCfg.urlTemplate, {
      attribution: layerCfg.attribution,
      maxZoom: layerCfg.maxZoom,
      errorTileUrl: '/assets/leaflet-empty.gif',
    });
    this.tile.on('tileerror', () => this.tilesFailed.set(true));
    this.tile.addTo(this.map);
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
    const pinTitle = this.transloco.translate('map.selectedLocation');
    this.marker = this.L.marker([coords.lat, coords.lon], {
      draggable: options.draggable,
      keyboard: true,
      title: pinTitle && pinTitle !== 'map.selectedLocation' ? pinTitle : 'Selected location',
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

  private async renderCommunityMarkers(
    items: CivicMapMarker[],
    selectedId: number | null,
  ): Promise<void> {
    if (!this.L || !this.map || this.mode() === 'picker') {
      return;
    }
    this.clearCommunityMarkers();
    if (items.length === 0) {
      return;
    }

    const created: Marker[] = [];
    for (const item of items) {
      const selected = selectedId === item.id;
      const icon = this.L.divIcon({
        className: 'cp-community-marker-wrap',
        html: '',
        iconSize: [44, 44],
        iconAnchor: [22, 40],
      });
      const marker = this.L.marker([item.lat, item.lon], {
        icon,
        keyboard: true,
        title: item.accessibleName,
        riseOnHover: true,
      });
      const decorate = () => {
        const el = marker.getElement();
        if (!el) {
          return;
        }
        el.setAttribute('role', 'button');
        el.setAttribute('aria-label', item.accessibleName);
        el.setAttribute('tabindex', '0');
        el.setAttribute('title', item.accessibleName);
        while (el.firstChild) {
          el.removeChild(el.firstChild);
        }
        el.appendChild(this.buildMarkerGlyph(item, selected));
      };
      marker.on('add', decorate);
      const activate = () => this.markerActivate.emit(item.id);
      marker.on('click', activate);
      marker.on('keydown', (event: { originalEvent?: KeyboardEvent }) => {
        const key = event.originalEvent?.key;
        if (key === 'Enter' || key === ' ') {
          event.originalEvent?.preventDefault();
          activate();
        }
      });
      created.push(marker);
    }

    this.communityMarkers = created;
    if (this.clustered()) {
      const { MarkerClusterGroup } = await loadMarkerCluster();
      if (this.destroyed || !this.map) {
        return;
      }
      const group = new MarkerClusterGroup({
        showCoverageOnHover: false,
        iconCreateFunction: (cluster: { getChildCount: () => number }) => {
          const bubble = document.createElement('span');
          bubble.className = 'cp-community-cluster';
          bubble.textContent = String(cluster.getChildCount());
          return this.L!.divIcon({
            className: 'cp-community-cluster-wrap',
            html: bubble.outerHTML,
            iconSize: [44, 44],
            iconAnchor: [22, 22],
          });
        },
      }) as unknown as ClusterLayer;
      for (const marker of created) {
        group.addLayer(marker);
      }
      group.addTo(this.map);
      this.cluster = group;
    } else {
      for (const marker of created) {
        marker.addTo(this.map);
      }
    }
  }

  private buildMarkerGlyph(item: CivicMapMarker, selected: boolean): HTMLElement {
    const wrap = document.createElement('span');
    wrap.className = selected
      ? 'cp-community-marker cp-community-marker--selected'
      : 'cp-community-marker';
    const closed = item.status === 'CLOSED';
    wrap.dataset['tone'] = closed ? 'closed' : item.priority.toLowerCase();
    const glyph = document.createElement('span');
    glyph.className = 'cp-community-marker__glyph';
    glyph.setAttribute('aria-hidden', 'true');
    if (closed) {
      glyph.textContent = '✓';
    } else if (item.priority === 'HIGH') {
      glyph.textContent = '|||';
    } else if (item.priority === 'MEDIUM') {
      glyph.textContent = '||';
    } else {
      glyph.textContent = '|';
    }
    wrap.appendChild(glyph);
    if (item.mine) {
      const badge = document.createElement('span');
      badge.className = 'cp-community-marker__mine';
      badge.setAttribute('aria-hidden', 'true');
      wrap.appendChild(badge);
    }
    return wrap;
  }

  private clearCommunityMarkers(): void {
    if (this.cluster && this.map) {
      this.cluster.clearLayers();
      this.map.removeLayer(this.cluster as unknown as TileLayer);
      this.cluster = null;
    }
    for (const marker of this.communityMarkers) {
      marker.remove();
    }
    this.communityMarkers = [];
  }
}
