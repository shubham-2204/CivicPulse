import {
  ChangeDetectionStrategy,
  Component,
  computed,
  DestroyRef,
  inject,
  OnInit,
  signal,
  viewChild,
} from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { TranslocoPipe, TranslocoService } from '@jsverse/transloco';
import { catchError, finalize, firstValueFrom, map, of, switchMap } from 'rxjs';
import { ApiClient } from '../../core/api/api-client';
import type { CommunityCardView, CommunityListView } from '../../core/contracts/community';
import type { ZoneItemView, ZonesView } from '../../core/contracts/locations';
import { ApiProblemError } from '../../core/contracts/problem';
import { zoneDisplayName } from '../../core/formatting/zone-label';
import { inlineErrorContext } from '../../core/interceptors/problem.interceptor';
import { PreferenceService } from '../../core/preferences/preference.service';
import { CommunityAreaStore } from '../../core/session/community-area.store';
import { SessionService } from '../../core/session/session.service';
import { CpPageHeaderComponent } from '../../shared/display/cp-page-header.component';
import { CpEmptyStateComponent } from '../../shared/feedback/cp-empty-state.component';
import { CpLoadingIndicatorComponent } from '../../shared/feedback/cp-loading-indicator.component';
import { CpMessageBannerComponent } from '../../shared/feedback/cp-message-banner.component';
import { CivicMapComponent } from '../../shared/map/cp-civic-map.component';
import type { CivicMapMarker, MapCoordinates } from '../../shared/map/map-types';
import { AreaBarComponent, type AreaPick } from './area-bar.component';
import { CommunityIssueCardComponent } from './community-issue-card.component';
import { MapLegendComponent } from './map-legend.component';
import {
  communityQueryParams,
  parseCommunityQuery,
  type CommunityQuery,
} from './pd01-community-query';

const COMMUNITY_CAP = 200;

/** SCR-08 Community map and nearby feed (IMP-156/157). PD-01 query syntax decided by OD-5. */
@Component({
  selector: 'cp-community-page',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [
    TranslocoPipe,
    RouterLink,
    CpPageHeaderComponent,
    AreaBarComponent,
    CivicMapComponent,
    MapLegendComponent,
    CommunityIssueCardComponent,
    CpEmptyStateComponent,
    CpLoadingIndicatorComponent,
    CpMessageBannerComponent,
  ],
  template: `
    <section class="cp-community">
      <cp-page-header [titleKey]="titleKey()" descriptionKey="community.description" />

      <cp-area-bar
        [areaLabel]="areaLabel()"
        [hasSavedHome]="hasSavedHome()"
        [areaSet]="areaSet()"
        [radiusKm]="radiusKm()"
        [zones]="zones()"
        [selectedZone]="selectedZone()"
        (homeArea)="useHomeArea()"
        (cleared)="clearArea()"
        (radiusChange)="onRadius($event)"
        (picked)="onPick($event)"
        (zonePicked)="selectedZone.set($event)"
      />

      @if (areaError(); as err) {
        <cp-message-banner tone="error" [bodyKey]="err" />
      }
      @if (loadError(); as err) {
        <cp-message-banner tone="error" [bodyKey]="err" />
      }

      <div class="cp-community__layout">
        <div class="cp-community__map">
          <cp-civic-map
            [centre]="mapCentre()"
            [markers]="mapMarkers()"
            [selectedMarkerId]="selectedId()"
            [clustered]="true"
            [showLayerSwitch]="true"
            [layer]="layer()"
            [ariaLabel]="'community.mapAria' | transloco"
            (markerActivate)="onMarker($event)"
            (layerChange)="layer.set($event)"
          />
          <cp-map-legend />
        </div>

        <div class="cp-community__feed">
          <p class="cp-visually-hidden" aria-live="polite">{{ selectionAnnouncement() }}</p>
          @if (loading()) {
            <cp-loading-indicator />
          } @else if (items().length === 0) {
            <cp-empty-state messageKey="community.empty" />
            <p class="cp-community__empty-actions">
              <button type="button" class="cp-community__widen" (click)="focusRadius()">
                {{ 'community.widen' | transloco }}
              </button>
              @if (isCitizen()) {
                <a routerLink="/report">{{ 'community.report' | transloco }}</a>
              }
            </p>
          } @else {
            <ul class="cp-community__list">
              @for (item of items(); track item.complaintId) {
                <li>
                  <cp-community-issue-card
                    [item]="item"
                    [zoneLabel]="zoneLabel(item.zoneCode)"
                    [selected]="selectedId() === item.complaintId"
                    [showYours]="showYours(item)"
                    [showDistance]="areaHasCentre()"
                    [showSupport]="canSupport(item)"
                    [supporting]="supportingId() === item.complaintId"
                    [supportErrorKey]="supportErrors()[item.complaintId] ?? null"
                    (support)="onSupport(item)"
                  />
                </li>
              }
            </ul>
            @if (items().length >= cap) {
              <p class="cp-community__cap">{{ 'community.capped' | transloco }}</p>
            }
          }
        </div>
      </div>
    </section>
  `,
  styles: `
    .cp-community {
      display: flex;
      flex-direction: column;
      gap: var(--cp-space-4);
    }
    .cp-community__layout {
      display: flex;
      flex-direction: column;
      gap: var(--cp-space-4);
    }
    .cp-community__map cp-civic-map {
      display: block;
      height: 18rem;
    }
    .cp-community__list {
      list-style: none;
      margin: 0;
      padding: 0;
      display: flex;
      flex-direction: column;
      gap: var(--cp-space-3);
    }
    .cp-community__empty-actions,
    .cp-community__cap {
      display: flex;
      flex-wrap: wrap;
      gap: var(--cp-space-3);
      margin: 0;
    }
    .cp-community__widen {
      min-height: var(--cp-touch-target);
      background: none;
      border: 0;
      color: var(--cp-color-text-link);
      text-decoration: underline;
      font: inherit;
      cursor: pointer;
    }
    .cp-visually-hidden {
      position: absolute;
      width: 1px;
      height: 1px;
      overflow: hidden;
      clip: rect(0 0 0 0);
    }
    @media (min-width: 48rem) {
      .cp-community__map cp-civic-map {
        height: 24rem;
      }
    }
    @media (min-width: 56rem) {
      .cp-community__layout {
        flex-direction: row;
        align-items: stretch;
      }
      .cp-community__map {
        flex: 0 0 58%;
      }
      .cp-community__map cp-civic-map {
        height: 32rem;
      }
      .cp-community__feed {
        flex: 1;
        max-height: 32rem;
        overflow: auto;
      }
    }
  `,
})
export class CommunityPageComponent implements OnInit {
  private readonly api = inject(ApiClient);
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly session = inject(SessionService);
  private readonly areaStore = inject(CommunityAreaStore);
  private readonly transloco = inject(TranslocoService);
  private readonly preferences = inject(PreferenceService);
  private readonly areaBar = viewChild(AreaBarComponent);

  readonly cap = COMMUNITY_CAP;
  readonly isMapEntry = computed(() => this.route.snapshot.routeConfig?.path === 'map');
  readonly titleKey = computed(() =>
    this.isMapEntry() ? 'community.mapTitle' : 'community.feedTitle',
  );

  readonly loading = signal(true);
  readonly items = signal<CommunityCardView[]>([]);
  readonly selectedId = signal<number | null>(null);
  readonly areaError = signal<string | null>(null);
  readonly loadError = signal<string | null>(null);
  readonly hasSavedHome = signal(false);
  readonly homeCoords = signal<MapCoordinates | null>(null);
  readonly zones = signal<ZoneItemView[]>([]);
  readonly zonesView = signal<ZonesView | null>(null);
  readonly selectedZone = signal('');
  readonly radiusKm = signal(5);
  readonly areaSet = signal(false);
  readonly areaHasCentre = signal(false);
  readonly areaLabel = signal('');
  readonly mapCentre = signal<MapCoordinates | null>(null);
  readonly layer = signal<'street' | 'satellite'>('street');
  readonly supportingId = signal<number | null>(null);
  readonly supportErrors = signal<Record<number, string>>({});
  readonly query = signal<CommunityQuery>({ lat: null, lon: null, radiusKm: null, invalid: false });

  readonly mapMarkers = computed((): CivicMapMarker[] =>
    this.items().map((item) => ({
      id: item.complaintId,
      lat: item.latitude,
      lon: item.longitude,
      title: item.title,
      priority: item.priority,
      status: item.status,
      mine: this.isMapEntry() && this.isCitizen() && item.mine,
      accessibleName: this.markerName(item),
    })),
  );

  zoneLabel(code: string): string {
    return zoneDisplayName(code, this.zonesView(), this.preferences.language());
  }

  readonly selectionAnnouncement = computed(() => {
    const id = this.selectedId();
    if (id == null) {
      return '';
    }
    const index = this.items().findIndex((item) => item.complaintId === id);
    if (index < 0) {
      return '';
    }
    return this.transloco.translate('community.selected', {
      n: index + 1,
      m: this.items().length,
    });
  });

  private readonly destroyRef = inject(DestroyRef);
  private loadSeq = 0;

  ngOnInit(): void {
    void this.bootstrap();
    this.route.queryParamMap
      .pipe(
        takeUntilDestroyed(this.destroyRef),
        switchMap((params) => {
          const parsed = parseCommunityQuery(params);
          this.query.set(parsed);
          return this.loadList();
        }),
      )
      .subscribe();
  }

  isCitizen(): boolean {
    return this.session.user()?.role === 'CITIZEN';
  }

  showYours(item: CommunityCardView): boolean {
    return this.isMapEntry() && this.isCitizen() && item.mine;
  }

  canSupport(item: CommunityCardView): boolean {
    if (!this.isCitizen() || item.mine) {
      return false;
    }
    if (item.supportedByMe) {
      return true;
    }
    return item.status !== 'CLOSED' && item.status !== 'REJECTED';
  }

  onMarker(id: number): void {
    this.selectedId.set(id);
    const reduce =
      typeof matchMedia === 'function' && matchMedia('(prefers-reduced-motion: reduce)').matches;
    const el = document.getElementById(`community-card-${id}`);
    el?.scrollIntoView({ behavior: reduce ? 'auto' : 'smooth', block: 'nearest' });
  }

  focusRadius(): void {
    this.areaBar()?.focusRadius();
  }

  async useHomeArea(): Promise<void> {
    const home = this.homeCoords();
    if (!home) {
      return;
    }
    await this.writeQuery({ lat: home.lat, lon: home.lon, radiusKm: this.radiusKm() });
  }

  async clearArea(): Promise<void> {
    this.areaStore.clear();
    await this.writeQuery({ radiusKm: this.radiusKm() });
  }

  async onRadius(radiusKm: number): Promise<void> {
    this.radiusKm.set(radiusKm);
    const current = this.query();
    await this.writeQuery({
      lat: current.lat ? Number(current.lat) : null,
      lon: current.lon ? Number(current.lon) : null,
      radiusKm,
    });
  }

  async onPick(pick: AreaPick): Promise<void> {
    this.areaStore.setArea(pick.lat, pick.lon);
    await this.writeQuery({ lat: pick.lat, lon: pick.lon, radiusKm: this.radiusKm() });
  }

  async onSupport(item: CommunityCardView): Promise<void> {
    this.supportingId.set(item.complaintId);
    this.supportErrors.update((current) => {
      const next = { ...current };
      delete next[item.complaintId];
      return next;
    });
    try {
      const result = await firstValueFrom(
        this.api.supportCommunityIssue(item.complaintId, inlineErrorContext()),
      );
      this.items.update((list) =>
        list.map((card) =>
          card.complaintId === item.complaintId
            ? { ...card, supportedByMe: true, supporterCount: result.supporterCount }
            : card,
        ),
      );
    } catch (error) {
      if (error instanceof ApiProblemError) {
        const code = error.problem.code;
        const key =
          code === 'SUPPORT_OWN' || code === 'SUPPORT_INACTIVE'
            ? `errors.${code}`
            : 'community.supportFailed';
        this.supportErrors.update((current) => ({ ...current, [item.complaintId]: key }));
      }
    } finally {
      this.supportingId.set(null);
    }
  }

  private async bootstrap(): Promise<void> {
    try {
      const [profile, zones] = await Promise.all([
        firstValueFrom(this.api.getProfile()),
        firstValueFrom(this.api.getZones()),
      ]);
      if (profile.homeLatitude != null && profile.homeLongitude != null) {
        this.hasSavedHome.set(true);
        this.homeCoords.set({ lat: profile.homeLatitude, lon: profile.homeLongitude });
      }
      this.zones.set(zones.zones);
      this.zonesView.set(zones);
    } catch {
      this.zones.set([]);
      this.zonesView.set(null);
    }

    const params = this.route.snapshot.queryParamMap;
    const parsed = parseCommunityQuery(params);
    if (!parsed.invalid && parsed.lat === null && parsed.lon === null) {
      const sessionArea = this.areaStore.getArea();
      if (sessionArea) {
        await this.writeQuery({
          lat: sessionArea.lat,
          lon: sessionArea.lon,
          radiusKm: parsed.radiusKm ? Number(parsed.radiusKm) : 5,
        });
      }
    }
  }

  private loadList() {
    const seq = ++this.loadSeq;
    const query = this.query();
    if (query.invalid) {
      this.loading.set(false);
      this.areaError.set('errors.AREA_INVALID');
      this.items.set([]);
      return of(null);
    }
    this.areaError.set(null);
    this.loadError.set(null);
    this.loading.set(true);
    const request = this.isMapEntry()
      ? this.api.getCommunityMap(query, inlineErrorContext())
      : this.api.getNearbyFeed(query, inlineErrorContext());
    return request.pipe(
      map((result: CommunityListView) => {
        this.items.set(result.items);
        this.radiusKm.set(result.area.radiusKm);
        this.areaHasCentre.set(result.area.lat != null && result.area.lon != null);
        this.areaSet.set(result.area.source !== 'CITY');
        this.areaLabel.set(this.labelFor(result));
        if (result.area.lat != null && result.area.lon != null) {
          this.mapCentre.set({ lat: result.area.lat, lon: result.area.lon });
        } else {
          this.mapCentre.set(this.session.city()?.centre ?? null);
        }
        return null;
      }),
      catchError((error: unknown) => {
        if (error instanceof ApiProblemError) {
          if (error.problem.code === 'AREA_INVALID') {
            this.areaError.set('errors.AREA_INVALID');
          } else {
            this.loadError.set('community.loadFailed');
          }
        } else {
          this.loadError.set('community.loadFailed');
        }
        this.items.set([]);
        return of(null);
      }),
      finalize(() => {
        if (seq === this.loadSeq) {
          this.loading.set(false);
        }
      }),
    );
  }

  private labelFor(result: CommunityListView): string {
    if (result.area.source === 'CITY') {
      return this.transloco.translate('community.area.city');
    }
    if (result.area.source === 'HOME') {
      return this.transloco.translate('community.area.homeLabel', { km: result.area.radiusKm });
    }
    return this.transloco.translate('community.area.requestLabel', { km: result.area.radiusKm });
  }

  private markerName(item: CommunityCardView): string {
    return this.transloco.translate('community.markerName', {
      title: item.title,
      priority: this.transloco.translate(`priority.${item.priority}`),
      status: this.transloco.translate(`status.chip.${item.status}`),
    });
  }

  private async writeQuery(next: {
    lat?: number | null;
    lon?: number | null;
    radiusKm?: number | null;
  }): Promise<void> {
    await this.router.navigate([], {
      relativeTo: this.route,
      queryParams: communityQueryParams(next),
    });
  }
}
