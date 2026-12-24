import {
  afterNextRender,
  ChangeDetectionStrategy,
  Component,
  ElementRef,
  inject,
  input,
  output,
  signal,
  viewChild,
} from '@angular/core';
import { TranslocoPipe } from '@jsverse/transloco';
import { firstValueFrom } from 'rxjs';
import { ApiClient } from '../../core/api/api-client';
import type { AddressSearchItem, ZoneItemView } from '../../core/contracts/locations';
import { PreferenceService } from '../../core/preferences/preference.service';
import { CpButtonComponent } from '../../shared/actions/cp-button.component';
import { CpFormFieldComponent } from '../../shared/forms/cp-form-field.component';
import {
  DeviceLocationError,
  DeviceLocationService,
} from '../../shared/map/device-location.service';

export interface AreaPick {
  lat: number;
  lon: number;
  label: string;
}

/** C-49 area bar (IMP-156). Zone centres come from API-08 (TA-05, OD-2). */
@Component({
  selector: 'cp-area-bar',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [TranslocoPipe, CpButtonComponent, CpFormFieldComponent],
  template: `
    <section class="cp-area-bar" [attr.aria-label]="'community.area.label' | transloco">
      <p class="cp-area-bar__current">
        <span class="cp-area-bar__kicker">{{ 'community.area.current' | transloco }}</span>
        {{ areaLabel() }}
      </p>

      <div class="cp-area-bar__always">
        @if (hasSavedHome()) {
          <cp-button variant="secondary" type="button" (click)="homeArea.emit()">
            {{ 'community.area.home' | transloco }}
          </cp-button>
        }
        <cp-button
          variant="secondary"
          type="button"
          [busy]="locating()"
          (click)="useDeviceLocation()"
        >
          {{ 'map.useDeviceLocation' | transloco }}
        </cp-button>
        @if (areaSet()) {
          <cp-button variant="tertiary" type="button" (click)="cleared.emit()">
            {{ 'community.area.clear' | transloco }}
          </cp-button>
        }
      </div>

      <details class="cp-area-bar__more" [attr.open]="wide() ? true : null">
        <summary>{{ 'community.area.change' | transloco }}</summary>
        <div class="cp-area-bar__controls">
          <cp-form-field labelKey="community.area.zone" controlId="area-zone">
            <select
              id="area-zone"
              class="cp-area-bar__select"
              [value]="selectedZone()"
              (change)="onZone($event)"
            >
              <option value="">{{ 'community.area.chooseZone' | transloco }}</option>
              @for (zone of zones(); track zone.code) {
                <option [value]="zone.code">{{ zoneName(zone) }}</option>
              }
            </select>
          </cp-form-field>

          <cp-form-field labelKey="community.area.locality" controlId="area-locality">
            <input
              id="area-locality"
              class="cp-area-bar__search"
              type="search"
              [value]="searchText()"
              (input)="onSearchInput($event)"
              (keydown)="onSearchKey($event)"
              [attr.aria-expanded]="results().length > 0"
              aria-autocomplete="list"
              aria-controls="area-locality-results"
            />
            @if (searchUnavailable()) {
              <p class="cp-area-bar__hint" role="status">
                {{ 'community.area.searchUnavailable' | transloco }}
              </p>
            }
            @if (results().length > 0) {
              <ul
                id="area-locality-results"
                class="cp-area-bar__results"
                role="listbox"
                [attr.aria-label]="'community.area.locality' | transloco"
              >
                @for (item of results(); track item.label + item.lat; let i = $index) {
                  <li
                    role="option"
                    [attr.aria-selected]="highlight() === i"
                    [class.cp-area-bar__result--active]="highlight() === i"
                    (mousedown)="chooseResult(item)"
                  >
                    {{ item.label }}
                  </li>
                }
              </ul>
            }
          </cp-form-field>

          <div class="cp-area-bar__radius">
            <label for="area-radius">{{ 'community.area.radius' | transloco }}</label>
            <input
              #radiusRange
              id="area-radius"
              type="range"
              min="1"
              max="50"
              step="1"
              [value]="radiusKm()"
              (input)="onRadiusRange($event)"
              (keydown)="onRadiusKey($event)"
            />
            <label class="cp-area-bar__radius-num-label" for="area-radius-num">
              {{ 'community.area.radiusValue' | transloco: { km: radiusKm() } }}
            </label>
            <input
              id="area-radius-num"
              class="cp-area-bar__radius-num"
              type="number"
              min="1"
              max="50"
              step="1"
              [value]="radiusKm()"
              (change)="onRadiusNumber($event)"
            />
          </div>
        </div>
      </details>

      @if (locationErrorKey(); as err) {
        <p class="cp-area-bar__error" role="alert">{{ err | transloco }}</p>
      }
      <p class="cp-area-bar__privacy">{{ 'community.area.privacy' | transloco }}</p>
    </section>
  `,
  styles: `
    .cp-area-bar {
      display: flex;
      flex-direction: column;
      gap: var(--cp-space-3);
      padding: var(--cp-space-4);
      border: var(--cp-border-width-1) solid var(--cp-color-border-subtle);
      border-radius: var(--cp-radius-md);
      background: var(--cp-color-bg-surface);
    }
    .cp-area-bar__current {
      margin: 0;
      font-weight: var(--cp-font-weight-semibold);
    }
    .cp-area-bar__kicker {
      display: block;
      font-weight: var(--cp-font-weight-regular, 400);
      color: var(--cp-color-text-muted);
      font-size: var(--cp-font-size-caption);
    }
    .cp-area-bar__always,
    .cp-area-bar__controls {
      display: flex;
      flex-wrap: wrap;
      gap: var(--cp-space-3);
      align-items: end;
    }
    .cp-area-bar__more {
      display: block;
    }
    .cp-area-bar__more > summary {
      min-height: var(--cp-touch-target);
      display: flex;
      align-items: center;
      cursor: pointer;
    }
    .cp-area-bar__select,
    .cp-area-bar__search,
    .cp-area-bar__radius-num {
      min-height: var(--cp-touch-target);
      width: 100%;
      min-width: 12rem;
      padding: 0 var(--cp-space-3);
      border: var(--cp-border-width-1) solid var(--cp-color-border-control);
      border-radius: var(--cp-radius-md);
      background: var(--cp-color-bg-surface);
      color: var(--cp-color-text-primary);
      font: inherit;
    }
    .cp-area-bar__results {
      list-style: none;
      margin: var(--cp-space-1) 0 0;
      padding: 0;
      border: var(--cp-border-width-1) solid var(--cp-color-border-subtle);
      border-radius: var(--cp-radius-md);
      max-height: 12rem;
      overflow: auto;
    }
    .cp-area-bar__results li {
      min-height: var(--cp-touch-target);
      padding: var(--cp-space-2) var(--cp-space-3);
      cursor: pointer;
    }
    .cp-area-bar__result--active {
      background: var(--cp-color-bg-sunken);
    }
    .cp-area-bar__radius {
      display: flex;
      flex-wrap: wrap;
      gap: var(--cp-space-2);
      align-items: center;
    }
    .cp-area-bar__radius input[type='range'] {
      width: 10rem;
      min-height: var(--cp-touch-target);
    }
    .cp-area-bar__radius-num {
      width: 5rem;
      min-width: 5rem;
    }
    .cp-area-bar__error {
      margin: 0;
      color: var(--cp-color-error-text);
    }
    .cp-area-bar__hint,
    .cp-area-bar__privacy {
      margin: 0;
      color: var(--cp-color-text-muted);
      font-size: var(--cp-font-size-caption);
    }
    @media (min-width: 56rem) {
      .cp-area-bar__more > summary {
        display: none;
      }
    }
  `,
})
export class AreaBarComponent {
  private readonly api = inject(ApiClient);
  private readonly deviceLocation = inject(DeviceLocationService);
  private readonly preferences = inject(PreferenceService);
  private readonly radiusRange = viewChild<ElementRef<HTMLInputElement>>('radiusRange');

  readonly areaLabel = input.required<string>();
  readonly hasSavedHome = input(false);
  readonly areaSet = input(false);
  readonly radiusKm = input(5);
  readonly zones = input<ZoneItemView[]>([]);
  readonly selectedZone = input('');

  readonly homeArea = output<void>();
  readonly cleared = output<void>();
  readonly radiusChange = output<number>();
  readonly picked = output<AreaPick>();
  readonly zonePicked = output<string>();

  readonly wide = signal(false);
  readonly locating = signal(false);
  readonly locationErrorKey = signal<string | null>(null);
  readonly searchText = signal('');
  readonly results = signal<AddressSearchItem[]>([]);
  readonly highlight = signal(0);
  readonly searchUnavailable = signal(false);

  private searchTimer: ReturnType<typeof setTimeout> | null = null;

  constructor() {
    afterNextRender(() => {
      if (typeof matchMedia !== 'function') {
        return;
      }
      const mq = matchMedia('(min-width: 56rem)');
      this.wide.set(mq.matches);
      mq.addEventListener('change', (event) => this.wide.set(event.matches));
    });
  }

  zoneName(zone: ZoneItemView): string {
    return this.preferences.language() === 'hi' ? zone.nameHi : zone.nameEn;
  }

  focusRadius(): void {
    this.radiusRange()?.nativeElement.focus();
  }

  onZone(event: Event): void {
    const code = (event.target as HTMLSelectElement).value;
    if (!code) {
      return;
    }
    const zone = this.zones().find((item) => item.code === code);
    if (!zone) {
      return;
    }
    this.zonePicked.emit(code);
    this.picked.emit({
      lat: zone.centre.lat,
      lon: zone.centre.lon,
      label: this.zoneName(zone),
    });
  }

  onSearchInput(event: Event): void {
    const value = (event.target as HTMLInputElement).value;
    this.searchText.set(value);
    this.searchUnavailable.set(false);
    if (this.searchTimer) {
      clearTimeout(this.searchTimer);
    }
    const trimmed = value.trim();
    if (trimmed.length < 2) {
      this.results.set([]);
      return;
    }
    this.searchTimer = setTimeout(() => {
      void this.runSearch(trimmed);
    }, 400);
  }

  onSearchKey(event: KeyboardEvent): void {
    const items = this.results();
    if (event.key === 'Escape') {
      this.results.set([]);
      return;
    }
    if (items.length === 0) {
      return;
    }
    if (event.key === 'ArrowDown') {
      event.preventDefault();
      this.highlight.set((this.highlight() + 1) % items.length);
    } else if (event.key === 'ArrowUp') {
      event.preventDefault();
      this.highlight.set((this.highlight() - 1 + items.length) % items.length);
    } else if (event.key === 'Enter') {
      event.preventDefault();
      const item = items[this.highlight()];
      if (item) {
        this.chooseResult(item);
      }
    }
  }

  chooseResult(item: AddressSearchItem): void {
    this.searchText.set(item.label);
    this.results.set([]);
    this.picked.emit({ lat: item.lat, lon: item.lon, label: item.label });
  }

  onRadiusRange(event: Event): void {
    this.emitRadius(Number((event.target as HTMLInputElement).value));
  }

  onRadiusNumber(event: Event): void {
    this.emitRadius(Number((event.target as HTMLInputElement).value));
  }

  onRadiusKey(event: KeyboardEvent): void {
    if (event.key === 'PageUp') {
      event.preventDefault();
      this.emitRadius(this.radiusKm() + 5);
    } else if (event.key === 'PageDown') {
      event.preventDefault();
      this.emitRadius(this.radiusKm() - 5);
    }
  }

  async useDeviceLocation(): Promise<void> {
    if (this.locating()) {
      return;
    }
    this.locating.set(true);
    this.locationErrorKey.set(null);
    try {
      const position = await this.deviceLocation.getCurrentPosition();
      this.picked.emit({
        lat: position.lat,
        lon: position.lon,
        label: '',
      });
    } catch (error) {
      if (error instanceof DeviceLocationError && error.code === 'permission-denied') {
        this.locationErrorKey.set('map.locationDenied');
      } else {
        this.locationErrorKey.set('map.locationUnavailable');
      }
    } finally {
      this.locating.set(false);
    }
  }

  private emitRadius(value: number): void {
    if (!Number.isInteger(value) || value < 1 || value > 50) {
      return;
    }
    this.radiusChange.emit(value);
  }

  private async runSearch(q: string): Promise<void> {
    try {
      const result = await firstValueFrom(this.api.searchLocalities(q));
      const language = this.preferences.language();
      this.results.set(
        result.items.map((item) => ({
          label: language === 'hi' ? item.labelHi : item.labelEn,
          lat: item.lat,
          lon: item.lon,
          source: 'LOCAL',
        })),
      );
      this.highlight.set(0);
      this.searchUnavailable.set(false);
    } catch {
      this.results.set([]);
      this.searchUnavailable.set(true);
    }
  }
}
