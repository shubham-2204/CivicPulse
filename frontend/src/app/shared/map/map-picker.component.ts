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
import { TranslocoPipe } from '@jsverse/transloco';
import { SessionService } from '../../core/session.service';
import { CpButtonComponent } from '../actions/cp-button.component';
import { CpFormFieldComponent } from '../forms/cp-form-field.component';
import { CpTextInputComponent } from '../forms/cp-text-input.component';
import { CivicMapComponent } from './civic-map.component';
import { DeviceLocationError, DeviceLocationService } from './device-location.service';
import type { MapCoordinates } from './map-types';

/** C-36 pin picker: map click/drag, device location, typed coordinates (IMP-120). */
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
      <cp-civic-map
        mode="picker"
        [pin]="pin()"
        [centre]="centre()"
        [ariaLabel]="'map.pickerAria' | transloco"
        (pinChange)="onPinChange($event)"
      />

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
    .cp-map-picker__hint {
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

  readonly initial = input<MapCoordinates | null>(null);
  readonly pinChange = output<MapCoordinates>();

  readonly pin = signal<MapCoordinates | null>(null);
  readonly locating = signal(false);
  readonly locationErrorKey = signal<string | null>(null);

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
      }
    });
  }

  onPinChange(coords: MapCoordinates): void {
    this.pin.set(coords);
    this.syncForm(coords);
    this.pinChange.emit(coords);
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

  private syncForm(coords: MapCoordinates): void {
    this.coordsForm.setValue({
      lat: String(coords.lat),
      lon: String(coords.lon),
    });
  }
}
