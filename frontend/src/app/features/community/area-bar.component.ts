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
  templateUrl: './area-bar.component.html',
  styleUrl: './area-bar.component.css',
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
