import {
  ChangeDetectionStrategy,
  Component,
  computed,
  effect,
  inject,
  input,
  output,
  signal,
} from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { TranslocoPipe, TranslocoService } from '@jsverse/transloco';
import { firstValueFrom } from 'rxjs';
import { ApiClient } from '../../core/api/api-client';
import type { AddressSearchItem, ZonesView } from '../../core/contracts/locations';
import { zoneDisplayName } from '../../core/formatting/zone-label';
import { PreferenceService } from '../../core/preferences/preference.service';
import { SessionService } from '../../core/session/session.service';
import { CpButtonComponent } from '../actions/cp-button.component';
import { CpFormFieldComponent } from '../forms/cp-form-field.component';
import { CpTextInputComponent } from '../forms/cp-text-input.component';
import { CivicMapComponent } from './cp-civic-map.component';
import { DeviceLocationError, DeviceLocationService } from './device-location.service';
import type { MapCoordinates } from './map-types';

/** C-36 pin picker: search, map click/drag, device location, typed coordinates (IMP-120/121). */
@Component({
  selector: 'cp-map-picker',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [
    ReactiveFormsModule,
    TranslocoPipe,
    CivicMapComponent,
    CpFormFieldComponent,
    CpTextInputComponent,
    CpButtonComponent,
  ],
  template: `
    <div class="cp-map-picker">
      <cp-form-field labelKey="map.search" controlId="map-search">
        <input
          id="map-search"
          class="cp-map-picker__search"
          type="search"
          [value]="searchText()"
          (input)="onSearchInput($event)"
          (keydown)="onSearchKey($event)"
          [attr.aria-expanded]="results().length > 0"
          aria-autocomplete="list"
          aria-controls="map-search-results"
        />
      </cp-form-field>
      @if (searchUnavailable()) {
        <p class="cp-map-picker__hint" role="status">{{ 'map.searchUnavailable' | transloco }}</p>
      }
      @if (results().length > 0) {
        <ul
          id="map-search-results"
          class="cp-map-picker__results"
          role="listbox"
          [attr.aria-label]="'map.search' | transloco"
        >
          @for (item of results(); track item.label + item.lat; let i = $index) {
            <li
              role="option"
              [attr.aria-selected]="highlight() === i"
              [class.cp-map-picker__result--active]="highlight() === i"
              (mousedown)="chooseResult(item)"
            >
              {{ item.label }}
            </li>
          }
        </ul>
      }

      <cp-civic-map
        mode="picker"
        [pin]="pin()"
        [centre]="centre()"
        [ariaLabel]="'map.pickerAria' | transloco"
        (pinChange)="onPinChange($event)"
      />

      @if (helperText(); as helper) {
        <p class="cp-map-picker__helper">{{ helper }}</p>
      }

      <div class="cp-map-picker__manual" [formGroup]="coordsForm">
        <cp-form-field labelKey="map.latitude" controlId="map-lat" [required]="true">
          <cp-text-input controlId="map-lat" inputmode="decimal" formControlName="lat" />
        </cp-form-field>
        <cp-form-field labelKey="map.longitude" controlId="map-lon" [required]="true">
          <cp-text-input controlId="map-lon" inputmode="decimal" formControlName="lon" />
        </cp-form-field>
        <cp-button variant="secondary" type="button" (click)="applyTyped()">
          {{ 'map.applyCoordinates' | transloco }}
        </cp-button>
        <cp-button
          variant="tertiary"
          type="button"
          [busy]="locating()"
          (click)="useDeviceLocation()"
        >
          {{ 'map.useDeviceLocation' | transloco }}
        </cp-button>
      </div>

      @if (locationErrorKey(); as err) {
        <p class="cp-map-picker__error" role="alert">{{ err | transloco }}</p>
      }
      @if (!hasPin()) {
        <p class="cp-map-picker__hint">{{ 'map.pinRequired' | transloco }}</p>
      }
    </div>
  `,
  styles: `
    .cp-map-picker {
      display: flex;
      flex-direction: column;
      gap: var(--cp-space-4);
    }
    .cp-map-picker__search {
      width: 100%;
      min-height: var(--cp-touch-target);
      padding: 0 var(--cp-space-3);
      border: var(--cp-border-width-1) solid var(--cp-color-border-control);
      border-radius: var(--cp-radius-md);
      background: var(--cp-color-bg-surface);
      color: inherit;
      font: inherit;
    }
    .cp-map-picker__results {
      margin: 0;
      padding: 0;
      list-style: none;
      border: var(--cp-border-width-1) solid var(--cp-color-border-subtle);
      border-radius: var(--cp-radius-md);
      background: var(--cp-color-bg-surface);
    }
    .cp-map-picker__results li {
      padding: var(--cp-space-3);
      cursor: pointer;
    }
    .cp-map-picker__result--active {
      background: var(--cp-color-bg-sunken);
    }
    .cp-map-picker__manual {
      display: grid;
      grid-template-columns: 1fr 1fr auto auto;
      gap: var(--cp-space-3);
      align-items: end;
    }
    @media (max-width: 40rem) {
      .cp-map-picker__manual {
        grid-template-columns: 1fr;
      }
    }
    .cp-map-picker__error {
      margin: 0;
      color: var(--cp-color-error-text);
    }
    .cp-map-picker__hint,
    .cp-map-picker__helper {
      margin: 0;
      color: var(--cp-color-text-muted);
      font-size: var(--cp-font-size-caption);
    }
  `,
})
export class MapPickerComponent {
  private readonly fb = inject(FormBuilder);
  private readonly session = inject(SessionService);
  private readonly deviceLocation = inject(DeviceLocationService);
  private readonly api = inject(ApiClient);
  private readonly preferences = inject(PreferenceService);
  private readonly transloco = inject(TranslocoService);

  readonly initial = input<MapCoordinates | null>(null);
  readonly pinChange = output<MapCoordinates>();
  readonly addressSuggestion = output<string>();

  readonly pin = signal<MapCoordinates | null>(null);
  readonly locating = signal(false);
  readonly locationErrorKey = signal<string | null>(null);
  readonly searchText = signal('');
  readonly results = signal<AddressSearchItem[]>([]);
  readonly highlight = signal(0);
  readonly searchUnavailable = signal(false);
  readonly helperText = signal<string | null>(null);
  private readonly zones = signal<ZonesView | null>(null);
  private searchTimer: ReturnType<typeof setTimeout> | null = null;
  private reverseSeq = 0;

  readonly centre = computed(
    () => this.pin() ?? this.initial() ?? this.session.city()?.centre ?? null,
  );
  readonly hasPin = computed(() => this.pin() !== null);

  readonly coordsForm = this.fb.nonNullable.group({
    lat: ['', Validators.required],
    lon: ['', Validators.required],
  });

  constructor() {
    effect(() => {
      const start = this.initial();
      if (start && this.pin() === null) {
        this.pin.set(start);
        this.syncForm(start);
        void this.lookupPin(start, false);
      }
    });
    void this.loadZones();
  }

  onPinChange(coords: MapCoordinates): void {
    this.pin.set(coords);
    this.syncForm(coords);
    this.pinChange.emit(coords);
    void this.lookupPin(coords, true);
  }

  applyTyped(): void {
    this.coordsForm.markAllAsTouched();
    const lat = Number(this.coordsForm.controls.lat.value);
    const lon = Number(this.coordsForm.controls.lon.value);
    if (
      !Number.isFinite(lat) ||
      !Number.isFinite(lon) ||
      lat < -90 ||
      lat > 90 ||
      lon < -180 ||
      lon > 180
    ) {
      this.locationErrorKey.set('map.invalidCoordinates');
      return;
    }
    this.locationErrorKey.set(null);
    this.onPinChange({ lat, lon });
  }

  async useDeviceLocation(): Promise<void> {
    if (this.locating()) {
      return;
    }
    this.locating.set(true);
    this.locationErrorKey.set(null);
    try {
      const position = await this.deviceLocation.getCurrentPosition();
      this.onPinChange({ lat: position.lat, lon: position.lon });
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

  onSearchInput(event: Event): void {
    const value = (event.target as HTMLInputElement).value;
    this.searchText.set(value);
    this.searchUnavailable.set(false);
    if (this.searchTimer) {
      clearTimeout(this.searchTimer);
    }
    this.searchTimer = setTimeout(() => {
      void this.runSearch(value.trim());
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
    this.addressSuggestion.emit(item.label);
    this.onPinChange({ lat: item.lat, lon: item.lon });
  }

  private async loadZones(): Promise<void> {
    try {
      this.zones.set(await firstValueFrom(this.api.getZones()));
    } catch {
      this.zones.set(null);
    }
  }

  private async runSearch(q: string): Promise<void> {
    if (q.length < 2) {
      this.results.set([]);
      return;
    }
    try {
      if (q.length < 3) {
        const localities = await firstValueFrom(this.api.searchLocalities(q));
        const language = this.preferences.language();
        this.results.set(
          localities.items.map((item) => ({
            label: language === 'hi' ? item.labelHi : item.labelEn,
            lat: item.lat,
            lon: item.lon,
            source: 'LOCAL',
          })),
        );
        this.highlight.set(0);
        this.searchUnavailable.set(false);
        return;
      }
      const result = await firstValueFrom(this.api.searchAddresses(q));
      this.results.set(result.items);
      this.highlight.set(0);
      this.searchUnavailable.set(result.externalAvailable === false && result.items.length === 0);
    } catch {
      this.results.set([]);
      this.searchUnavailable.set(true);
    }
  }

  private async lookupPin(coords: MapCoordinates, suggestAddress: boolean): Promise<void> {
    const seq = ++this.reverseSeq;
    try {
      const reverse = await firstValueFrom(this.api.reverseGeocode(coords.lat, coords.lon));
      if (seq !== this.reverseSeq) {
        return;
      }
      if (reverse.address) {
        this.helperText.set(reverse.address);
        if (suggestAddress) {
          this.addressSuggestion.emit(reverse.address);
        }
        return;
      }
      if (reverse.nearestLocality) {
        const label =
          this.preferences.language() === 'hi'
            ? reverse.nearestLocality.labelHi
            : reverse.nearestLocality.labelEn;
        const near = this.transloco.translate('map.near', { locality: label });
        this.helperText.set(near);
        if (suggestAddress) {
          this.addressSuggestion.emit(near);
        }
        return;
      }
      this.helperText.set(this.otherAreasLabel());
    } catch {
      if (seq === this.reverseSeq) {
        this.helperText.set(null);
      }
    }
  }

  private otherAreasLabel(): string {
    const view = this.zones();
    if (!view) {
      return this.transloco.translate('map.otherAreas');
    }
    return zoneDisplayName(view.other.code, view, this.preferences.language());
  }

  private syncForm(coords: MapCoordinates): void {
    this.coordsForm.setValue({
      lat: String(coords.lat),
      lon: String(coords.lon),
    });
  }
}
