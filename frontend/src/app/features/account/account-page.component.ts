import { ChangeDetectionStrategy, Component, OnInit, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { TranslocoPipe } from '@jsverse/transloco';
import { firstValueFrom } from 'rxjs';
import { ApiClient } from '../../core/api/api-client';
import type { AppLanguage, ThemeChoice } from '../../core/contracts/domain';
import { ApiProblemError } from '../../core/contracts/problem';
import { ErrorMapper } from '../../core/errors/error-mapper';
import { inlineErrorContext } from '../../core/interceptors/problem.interceptor';
import { PreferenceService } from '../../core/preferences/preference.service';
import { SessionService } from '../../core/session/session.service';
import { CpPageHeaderComponent } from '../../shared/display/cp-page-header.component';
import { CpButtonComponent } from '../../shared/actions/cp-button.component';
import { CpRadioComponent } from '../../shared/forms/cp-radio.component';
import { CpFormFieldComponent } from '../../shared/forms/cp-form-field.component';
import { CpSelectComponent, type CpSelectOption } from '../../shared/forms/cp-select.component';
import { CpTextInputComponent } from '../../shared/forms/cp-text-input.component';
import { CpMessageBannerComponent } from '../../shared/feedback/cp-message-banner.component';
import { CpTagComponent } from '../../shared/labels/cp-tag.component';
import { MapPickerComponent } from '../../shared/map/cp-map-picker.component';
import type { MapCoordinates } from '../../shared/map/map-types';
import {
  profileAddressValidator,
  profileCityValidator,
  profileDateOfBirthValidator,
  profileDisplayNameValidator,
  profileErrorCodes,
  profileNeighbourhoodValidator,
  profilePhoneValidator,
  profilePostalCodeValidator,
} from './profile-validators';

/** SCR-16 Account (IMP-121). Language/theme apply on Save only (DO-04 provisional). */
@Component({
  selector: 'cp-account-page',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [
    ReactiveFormsModule,
    TranslocoPipe,
    CpPageHeaderComponent,
    CpFormFieldComponent,
    CpTextInputComponent,
    CpSelectComponent,
    CpRadioComponent,
    CpButtonComponent,
    CpMessageBannerComponent,
    CpTagComponent,
    MapPickerComponent,
  ],
  templateUrl: './account-page.component.html',
  styleUrl: './account-page.component.css',
})
export class AccountPageComponent implements OnInit {
  private readonly api = inject(ApiClient);
  private readonly fb = inject(FormBuilder);
  private readonly preferences = inject(PreferenceService);
  private readonly session = inject(SessionService);
  private readonly errors = inject(ErrorMapper);

  readonly loading = signal(true);
  readonly busy = signal(false);
  readonly saved = signal(false);
  readonly formErrorKey = signal<string | null>(null);
  readonly role = signal('CITIZEN');
  readonly memberSince = signal('');
  readonly homePin = signal<MapCoordinates | null>(null);
  private readonly fieldErrors = signal<Record<string, string[]> | null>(null);

  readonly languageOptions: CpSelectOption[] = [
    { value: 'en', labelKey: 'shell.langEn' },
    { value: 'hi', labelKey: 'shell.langHi' },
  ];

  readonly form = this.fb.nonNullable.group({
    displayName: ['', profileDisplayNameValidator()],
    email: [{ value: '', disabled: true }],
    language: this.fb.nonNullable.control<AppLanguage>('en', Validators.required),
    theme: this.fb.nonNullable.control<ThemeChoice>('system', Validators.required),
    dateOfBirth: ['', profileDateOfBirthValidator()],
    phone: ['', profilePhoneValidator()],
    address: ['', profileAddressValidator()],
    city: ['', profileCityValidator()],
    postalCode: ['', profilePostalCodeValidator()],
    neighbourhood: ['', profileNeighbourhoodValidator()],
  });

  readonly onTheme = (value: string): void => {
    if (value === 'light' || value === 'dark' || value === 'system') {
      this.form.controls.theme.setValue(value);
    }
  };

  ngOnInit(): void {
    void this.load();
  }

  serverError(field: string): string | null {
    return this.errors.fieldMessageFrom(this.fieldErrors(), field);
  }

  fieldError(field: string): string | null {
    return this.serverError(field);
  }

  onHomePin(coords: MapCoordinates): void {
    this.homePin.set(coords);
  }

  onAddressSuggestion(address: string): void {
    if (!this.form.controls.address.value.trim()) {
      this.form.controls.address.setValue(address);
    }
  }

  async save(): Promise<void> {
    this.form.markAllAsTouched();
    this.saved.set(false);
    this.formErrorKey.set(null);
    this.fieldErrors.set(null);
    const raw = this.form.getRawValue();
    const profileErrors = this.profileFieldErrors();
    if (Object.keys(profileErrors).length > 0) {
      this.fieldErrors.set(profileErrors);
      this.formErrorKey.set('account.errors.generic');
      return;
    }
    if (this.form.controls.displayName.invalid || this.busy()) {
      return;
    }

    this.busy.set(true);
    try {
      const pin = this.homePin();
      const updated = await firstValueFrom(
        this.api.updateProfile(
          {
            displayName: raw.displayName.trim(),
            dateOfBirth: raw.dateOfBirth || null,
            phone: raw.phone || null,
            address: raw.address || null,
            city: raw.city || null,
            postalCode: raw.postalCode || null,
            neighbourhood: raw.neighbourhood || null,
            language: raw.language,
            theme: raw.theme,
            homeLatitude: pin?.lat ?? null,
            homeLongitude: pin?.lon ?? null,
          },
          inlineErrorContext(),
        ),
      );
      // DO-04: apply language/theme only after successful Save (no draft preview).
      this.preferences.setLanguage(updated.language, { persistCookie: false });
      this.preferences.setTheme(updated.theme, { persistCookie: false });
      await this.session.refresh();
      this.saved.set(true);
    } catch (error) {
      if (error instanceof ApiProblemError) {
        this.fieldErrors.set(error.problem.errors ?? null);
        this.formErrorKey.set('account.errors.generic');
      } else {
        this.formErrorKey.set('account.errors.generic');
      }
    } finally {
      this.busy.set(false);
    }
  }

  private profileFieldErrors(): Record<string, string[]> {
    const fields = [
      'displayName',
      'dateOfBirth',
      'phone',
      'address',
      'city',
      'postalCode',
      'neighbourhood',
    ] as const;
    const errors: Record<string, string[]> = {};
    for (const field of fields) {
      const codes = profileErrorCodes(this.form.controls[field]);
      if (codes.length) {
        errors[field] = codes;
      }
    }
    return errors;
  }

  private async load(): Promise<void> {
    this.loading.set(true);
    try {
      const profile = await firstValueFrom(this.api.getProfile(inlineErrorContext()));
      this.role.set(profile.role);
      this.memberSince.set(profile.memberSince.slice(0, 10));
      this.form.patchValue({
        displayName: profile.displayName,
        email: profile.email,
        language: profile.language,
        theme: profile.theme,
        dateOfBirth: profile.dateOfBirth ?? '',
        phone: profile.phone ?? '',
        address: profile.address ?? '',
        city: profile.city ?? '',
        postalCode: profile.postalCode ?? '',
        neighbourhood: profile.neighbourhood ?? '',
      });
      if (profile.homeLatitude != null && profile.homeLongitude != null) {
        this.homePin.set({ lat: profile.homeLatitude, lon: profile.homeLongitude });
      }
    } catch {
      this.formErrorKey.set('account.errors.load');
    } finally {
      this.loading.set(false);
    }
  }
}
