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
import { CpRadioComponent } from '../../shared/forms/cp-choice.component';
import { CpFormFieldComponent } from '../../shared/forms/cp-form-field.component';
import { CpSelectComponent, type CpSelectOption } from '../../shared/forms/cp-select.component';
import { CpTextInputComponent } from '../../shared/forms/cp-text-input.component';
import { CpMessageBannerComponent } from '../../shared/feedback/cp-message-banner.component';
import { CpTagComponent } from '../../shared/labels/cp-tag.component';
import { MapPickerComponent } from '../../shared/map/cp-map-picker.component';
import type { MapCoordinates } from '../../shared/map/map-types';
import { profileClientErrors } from './profile-client-errors';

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
  template: `
    <section class="cp-account">
      <cp-page-header titleKey="account.title" descriptionKey="account.description" />

      @if (loading()) {
        <p>{{ 'common.loading' | transloco }}</p>
      } @else {
        @if (saved()) {
          <cp-message-banner tone="success" bodyKey="account.saved" />
        }
        @if (formErrorKey(); as err) {
          <cp-message-banner tone="error" [bodyKey]="err" />
        }

        <form class="cp-account__form" [formGroup]="form" (ngSubmit)="save()">
          <section class="cp-account__card">
            <h2>{{ 'account.identity' | transloco }}</h2>
            <cp-form-field
              labelKey="account.fields.displayName"
              controlId="account-display-name"
              [required]="true"
              [errorText]="fieldError('displayName')"
            >
              <cp-text-input
                controlId="account-display-name"
                formControlName="displayName"
                autocomplete="name"
              />
            </cp-form-field>
            <cp-form-field labelKey="account.fields.email" controlId="account-email">
              <cp-text-input controlId="account-email" formControlName="email" [readonly]="true" />
            </cp-form-field>
            <div class="cp-account__meta">
              <cp-tag [labelKey]="'role.' + role()" />
              <span>{{ 'account.memberSince' | transloco: { date: memberSince() } }}</span>
            </div>
          </section>

          <section class="cp-account__card">
            <h2>{{ 'account.preferences' | transloco }}</h2>
            <cp-form-field
              labelKey="account.fields.language"
              controlId="account-language"
              [required]="true"
            >
              <cp-select
                controlId="account-language"
                formControlName="language"
                [options]="languageOptions"
              />
            </cp-form-field>
            <fieldset class="cp-account__theme">
              <legend>{{ 'account.fields.theme' | transloco }}</legend>
              <cp-radio
                controlId="theme-system"
                name="account-theme"
                value="system"
                labelKey="account.theme.system"
                [checked]="form.controls.theme.value === 'system'"
                [selected]="onTheme"
              />
              <cp-radio
                controlId="theme-light"
                name="account-theme"
                value="light"
                labelKey="account.theme.light"
                [checked]="form.controls.theme.value === 'light'"
                [selected]="onTheme"
              />
              <cp-radio
                controlId="theme-dark"
                name="account-theme"
                value="dark"
                labelKey="account.theme.dark"
                [checked]="form.controls.theme.value === 'dark'"
                [selected]="onTheme"
              />
            </fieldset>
            <p class="cp-account__note">{{ 'account.textSizeNote' | transloco }}</p>
          </section>

          <section class="cp-account__card">
            <h2>{{ 'account.personal' | transloco }}</h2>
            <cp-form-field
              labelKey="account.fields.dateOfBirth"
              controlId="account-dob"
              [errorText]="fieldError('dateOfBirth')"
            >
              <cp-text-input controlId="account-dob" type="date" formControlName="dateOfBirth" />
            </cp-form-field>
            <cp-form-field
              labelKey="account.fields.phone"
              controlId="account-phone"
              [errorText]="fieldError('phone')"
            >
              <cp-text-input
                controlId="account-phone"
                type="tel"
                formControlName="phone"
                autocomplete="tel"
              />
            </cp-form-field>
            <cp-form-field
              labelKey="account.fields.address"
              controlId="account-address"
              [errorText]="fieldError('address')"
            >
              <cp-text-input
                controlId="account-address"
                formControlName="address"
                autocomplete="street-address"
              />
            </cp-form-field>
            <cp-form-field
              labelKey="account.fields.city"
              controlId="account-city"
              [errorText]="fieldError('city')"
            >
              <cp-text-input
                controlId="account-city"
                formControlName="city"
                autocomplete="address-level2"
              />
            </cp-form-field>
            <cp-form-field
              labelKey="account.fields.postalCode"
              controlId="account-postal"
              [errorText]="fieldError('postalCode')"
            >
              <cp-text-input
                controlId="account-postal"
                formControlName="postalCode"
                autocomplete="postal-code"
              />
            </cp-form-field>
            <cp-form-field
              labelKey="account.fields.neighbourhood"
              controlId="account-neighbourhood"
              [errorText]="fieldError('neighbourhood')"
            >
              <cp-text-input controlId="account-neighbourhood" formControlName="neighbourhood" />
            </cp-form-field>
          </section>

          <section class="cp-account__card">
            <h2>{{ 'account.homeLocation' | transloco }}</h2>
            <p class="cp-account__note">{{ 'account.geocodeNotice' | transloco }}</p>
            <cp-map-picker
              [initial]="homePin()"
              (pinChange)="onHomePin($event)"
              (addressSuggestion)="onAddressSuggestion($event)"
            />
          </section>

          <cp-button variant="primary" type="submit" [busy]="busy()" [disabled]="form.invalid">
            {{ 'account.save' | transloco }}
          </cp-button>
        </form>
      }
    </section>
  `,
  styles: `
    .cp-account {
      max-width: var(--cp-container-form);
      margin: 0 auto;
      display: flex;
      flex-direction: column;
      gap: var(--cp-space-5);
    }
    .cp-account__form {
      display: flex;
      flex-direction: column;
      gap: var(--cp-space-5);
    }
    .cp-account__card {
      display: flex;
      flex-direction: column;
      gap: var(--cp-space-4);
      padding: var(--cp-space-5);
      border: var(--cp-border-width-1) solid var(--cp-color-border-subtle);
      border-radius: var(--cp-radius-lg);
      background: var(--cp-color-bg-surface);
    }
    .cp-account__card h2 {
      margin: 0;
      font-size: var(--cp-font-size-h3);
    }
    .cp-account__meta {
      display: flex;
      flex-wrap: wrap;
      gap: var(--cp-space-3);
      align-items: center;
      color: var(--cp-color-text-secondary);
    }
    .cp-account__theme {
      display: flex;
      flex-wrap: wrap;
      gap: var(--cp-space-3);
      border: 0;
      margin: 0;
      padding: 0;
    }
    .cp-account__theme legend {
      padding: 0;
      margin-bottom: var(--cp-space-2);
      font-size: var(--cp-font-size-label);
      font-weight: var(--cp-font-weight-semibold);
    }
    .cp-account__note {
      margin: 0;
      color: var(--cp-color-text-muted);
      font-size: var(--cp-font-size-caption);
    }
  `,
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
    displayName: ['', [Validators.required, Validators.maxLength(80)]],
    email: [{ value: '', disabled: true }],
    language: this.fb.nonNullable.control<AppLanguage>('en', Validators.required),
    theme: this.fb.nonNullable.control<ThemeChoice>('system', Validators.required),
    dateOfBirth: [''],
    phone: [''],
    address: [''],
    city: [''],
    postalCode: [''],
    neighbourhood: [''],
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
    const client = profileClientErrors(
      {
        displayName: raw.displayName,
        dateOfBirth: raw.dateOfBirth,
        phone: raw.phone,
        address: raw.address,
        city: raw.city,
        postalCode: raw.postalCode,
        neighbourhood: raw.neighbourhood,
      },
      new Date().toISOString().slice(0, 10),
    );
    if (Object.keys(client).length > 0) {
      this.fieldErrors.set(client);
      this.formErrorKey.set('account.errors.generic');
      return;
    }
    if (this.form.invalid || this.busy()) {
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
