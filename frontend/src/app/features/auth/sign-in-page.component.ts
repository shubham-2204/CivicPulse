import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { Router } from '@angular/router';
import { TranslocoPipe } from '@jsverse/transloco';
import { firstValueFrom } from 'rxjs';
import { ApiClient } from '../../core/api/api-client';
import { ApiProblemError } from '../../core/contracts/problem';
import { ErrorMapper } from '../../core/errors/error-mapper';
import { inlineErrorContext } from '../../core/interceptors/problem.interceptor';
import { CommunityAreaStore } from '../../core/session/community-area.store';
import { SessionService } from '../../core/session/session.service';
import { ShellNoticesService } from '../../layout/shell-notices.service';
import { CpButtonComponent } from '../../shared/actions/cp-button.component';
import { CpTextLinkComponent } from '../../shared/actions/cp-text-link.component';
import { CpPageHeaderComponent } from '../../shared/display/cp-page-header.component';
import { CpMessageBannerComponent } from '../../shared/feedback/cp-message-banner.component';
import { CpFormFieldComponent } from '../../shared/forms/cp-form-field.component';
import { emailValidator } from '../../shared/forms/form-validators';
import { CpTextInputComponent } from '../../shared/forms/cp-text-input.component';
import { DeviceLocationService } from '../../shared/map/device-location.service';

/** SCR-04 Sign-in (IMP-119). */
@Component({
  selector: 'cp-sign-in-page',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [
    ReactiveFormsModule,
    TranslocoPipe,
    CpPageHeaderComponent,
    CpFormFieldComponent,
    CpTextInputComponent,
    CpButtonComponent,
    CpTextLinkComponent,
    CpMessageBannerComponent,
  ],
  template: `
    <section class="cp-auth-page">
      <cp-page-header titleKey="auth.signIn.title" descriptionKey="auth.signIn.description" />

      @if (showWelcome()) {
        <cp-message-banner
          tone="success"
          bodyKey="auth.signIn.welcomeBody"
          titleKey="auth.signIn.welcomeTitle"
        >
          <cp-button
            bannerAction
            variant="secondary"
            size="sm"
            [busy]="locating()"
            (click)="useMyLocation()"
          >
            {{ 'auth.signIn.useMyLocation' | transloco }}
          </cp-button>
          <cp-button bannerAction variant="tertiary" size="sm" (click)="dismissWelcome()">
            {{ 'auth.signIn.dismissWelcome' | transloco }}
          </cp-button>
        </cp-message-banner>
      }

      @if (locationNoticeKey(); as locKey) {
        <cp-message-banner tone="info" [bodyKey]="locKey" />
      }

      @if (demo(); as demoBlock) {
        <aside class="cp-auth-page__demo" [attr.aria-label]="'auth.signIn.demoLabel' | transloco">
          <h2>{{ 'auth.signIn.demoTitle' | transloco }}</h2>
          <p>{{ 'auth.signIn.demoPassword' | transloco: { password: demoBlock.password } }}</p>
          <ul>
            @for (account of demoBlock.accounts; track account.email) {
              <li>
                <button
                  type="button"
                  class="cp-auth-page__demo-fill"
                  (click)="fillDemo(account.email)"
                >
                  {{ 'role.' + account.role | transloco }} — {{ account.email }}
                </button>
              </li>
            }
          </ul>
        </aside>
      }

      @if (formErrorKey(); as bannerKey) {
        <cp-message-banner tone="error" [bodyKey]="bannerKey" />
      }

      <form class="cp-auth-page__form" [formGroup]="form" (ngSubmit)="submit()">
        <cp-form-field
          labelKey="auth.fields.email"
          controlId="sign-in-email"
          [required]="true"
          [errorKey]="clientErrorKey('email')"
          [errorText]="serverError('email')"
        >
          <cp-text-input
            controlId="sign-in-email"
            type="email"
            formControlName="email"
            autocomplete="username"
            [invalid]="!!clientErrorKey('email') || !!serverError('email')"
          />
        </cp-form-field>

        <cp-form-field
          labelKey="auth.fields.password"
          controlId="sign-in-password"
          [required]="true"
          [errorKey]="clientErrorKey('password')"
          [errorText]="serverError('password')"
        >
          <cp-text-input
            controlId="sign-in-password"
            type="password"
            formControlName="password"
            autocomplete="current-password"
            [showPasswordToggle]="true"
            [invalid]="!!clientErrorKey('password') || !!serverError('password')"
          />
        </cp-form-field>

        <cp-button variant="primary" type="submit" [busy]="busy()">
          {{ 'auth.signIn.submit' | transloco }}
        </cp-button>
      </form>

      <p class="cp-auth-page__switch">
        {{ 'auth.signIn.needAccount' | transloco }}
        <cp-text-link routerLink="/register">{{ 'shell.register' | transloco }}</cp-text-link>
      </p>
    </section>
  `,
  styles: `
    .cp-auth-page {
      max-width: 28rem;
      margin: 0 auto;
      display: flex;
      flex-direction: column;
      gap: var(--cp-space-5);
    }
    .cp-auth-page__form {
      display: flex;
      flex-direction: column;
      gap: var(--cp-space-4);
    }
    .cp-auth-page__switch {
      margin: 0;
      color: var(--cp-color-text-secondary);
    }
    .cp-auth-page__demo {
      padding: var(--cp-space-4);
      border: var(--cp-border-width-1) solid var(--cp-color-border-subtle);
      border-radius: var(--cp-radius-md);
      background: var(--cp-color-bg-sunken);
    }
    .cp-auth-page__demo h2 {
      margin: 0 0 var(--cp-space-2);
      font-size: var(--cp-font-size-h3);
    }
    .cp-auth-page__demo ul {
      margin: var(--cp-space-2) 0 0;
      padding: 0;
      list-style: none;
      display: flex;
      flex-direction: column;
      gap: var(--cp-space-2);
    }
    .cp-auth-page__demo-fill {
      appearance: none;
      border: 0;
      background: transparent;
      color: var(--cp-color-text-link);
      text-align: start;
      font: inherit;
      text-decoration: underline;
      cursor: pointer;
      min-height: var(--cp-touch-target);
    }
  `,
})
export class SignInPageComponent {
  private readonly fb = inject(FormBuilder);
  private readonly api = inject(ApiClient);
  private readonly session = inject(SessionService);
  private readonly router = inject(Router);
  private readonly notices = inject(ShellNoticesService);
  private readonly deviceLocation = inject(DeviceLocationService);
  private readonly communityArea = inject(CommunityAreaStore);
  private readonly errors = inject(ErrorMapper);

  readonly busy = signal(false);
  readonly locating = signal(false);
  readonly formErrorKey = signal<string | null>(null);
  readonly locationNoticeKey = signal<string | null>(null);
  readonly showWelcome = signal(false);
  private readonly fieldErrors = signal<Record<string, string[]> | null>(null);

  readonly demo = this.session.demo;

  readonly form = this.fb.nonNullable.group({
    email: ['', [Validators.required, emailValidator()]],
    password: ['', Validators.required],
  });

  constructor() {
    const nav = this.router.currentNavigation();
    const state = (nav?.extras.state ?? history.state) as { fromRegistration?: boolean } | null;
    if (state?.fromRegistration) {
      this.showWelcome.set(true);
      history.replaceState({ ...history.state, fromRegistration: undefined }, '');
    }
  }

  dismissWelcome(): void {
    this.showWelcome.set(false);
  }

  fillDemo(email: string): void {
    const password = this.demo()?.password ?? '';
    this.form.patchValue({ email, password });
  }

  clientErrorKey(field: string): string | null {
    const control = this.form.get(field);
    if (!control || !control.touched || !control.errors) {
      return null;
    }
    if (field === 'email') {
      return 'auth.errors.email';
    }
    return 'auth.errors.passwordRequired';
  }

  serverError(field: string): string | null {
    return this.errors.fieldMessageFrom(this.fieldErrors(), field);
  }

  async useMyLocation(): Promise<void> {
    if (this.locating()) {
      return;
    }
    this.locating.set(true);
    this.locationNoticeKey.set(null);
    try {
      const position = await this.deviceLocation.getCurrentPosition();
      this.communityArea.setArea(position.lat, position.lon);
      this.locationNoticeKey.set('auth.signIn.locationSaved');
      this.showWelcome.set(false);
    } catch {
      this.locationNoticeKey.set('auth.signIn.locationDenied');
      this.showWelcome.set(false);
    } finally {
      this.locating.set(false);
    }
  }

  async submit(): Promise<void> {
    this.form.markAllAsTouched();
    this.formErrorKey.set(null);
    this.fieldErrors.set(null);
    if (this.busy()) {
      return;
    }
    const email = this.form.controls.email.value.trim();
    const password = this.form.controls.password.value;
    if (!email || !password) {
      this.formErrorKey.set('auth.errors.invalidCredentials');
      return;
    }

    this.busy.set(true);
    try {
      const value = this.form.getRawValue();
      await firstValueFrom(
        this.api.login(
          {
            email: value.email.trim(),
            password: value.password,
          },
          inlineErrorContext(),
        ),
      );
      this.notices.clear();
      const view = await this.session.refresh();
      const landing = view.user?.landingPath ?? '/';
      await this.router.navigateByUrl(landing);
    } catch (error) {
      if (error instanceof ApiProblemError) {
        this.fieldErrors.set(error.problem.errors ?? null);
        this.formErrorKey.set(
          error.problem.code === 'INVALID_CREDENTIALS'
            ? 'auth.errors.invalidCredentials'
            : 'auth.errors.generic',
        );
      } else {
        this.formErrorKey.set('auth.errors.generic');
      }
    } finally {
      this.busy.set(false);
    }
  }
}
