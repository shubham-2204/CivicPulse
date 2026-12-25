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
  templateUrl: './sign-in-page.component.html',
  styleUrl: './sign-in-page.component.css',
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
