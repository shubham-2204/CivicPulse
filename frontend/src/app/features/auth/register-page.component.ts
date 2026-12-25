import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { Router } from '@angular/router';
import { TranslocoPipe } from '@jsverse/transloco';
import { firstValueFrom } from 'rxjs';
import { ApiClient } from '../../core/api/api-client';
import { ApiProblemError } from '../../core/contracts/problem';
import { ErrorMapper } from '../../core/errors/error-mapper';
import { inlineErrorContext } from '../../core/interceptors/problem.interceptor';
import { SessionService } from '../../core/session/session.service';
import { CpButtonComponent } from '../../shared/actions/cp-button.component';
import { CpTextLinkComponent } from '../../shared/actions/cp-text-link.component';
import { CpPageHeaderComponent } from '../../shared/display/cp-page-header.component';
import { CpMessageBannerComponent } from '../../shared/feedback/cp-message-banner.component';
import { CpFormFieldComponent } from '../../shared/forms/cp-form-field.component';
import { CpTextInputComponent } from '../../shared/forms/cp-text-input.component';
import {
  displayNameValidator,
  emailValidator,
  passwordMatchValidator,
  passwordRuleValidator,
} from '../../shared/forms/form-validators';

/** SCR-03 Register (IMP-119). */
@Component({
  selector: 'cp-register-page',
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
      <cp-page-header titleKey="auth.register.title" descriptionKey="auth.register.description" />

      @if (formErrorKey(); as bannerKey) {
        <cp-message-banner tone="error" [bodyKey]="bannerKey" />
      }

      <form class="cp-auth-page__form" [formGroup]="form" (ngSubmit)="submit()">
        <cp-form-field
          labelKey="auth.fields.displayName"
          controlId="register-display-name"
          [required]="true"
          [errorKey]="clientErrorKey('displayName')"
          [errorText]="serverError('displayName')"
        >
          <cp-text-input
            controlId="register-display-name"
            formControlName="displayName"
            autocomplete="name"
            [invalid]="hasFieldIssue('displayName')"
          />
        </cp-form-field>

        <cp-form-field
          labelKey="auth.fields.email"
          controlId="register-email"
          [required]="true"
          [errorKey]="clientErrorKey('email')"
          [errorText]="serverError('email')"
        >
          <cp-text-input
            controlId="register-email"
            type="email"
            formControlName="email"
            autocomplete="email"
            [invalid]="hasFieldIssue('email')"
          />
        </cp-form-field>

        <cp-form-field
          labelKey="auth.fields.password"
          controlId="register-password"
          [required]="true"
          hintKey="auth.hints.password"
          [errorKey]="clientErrorKey('password')"
          [errorText]="serverError('password')"
        >
          <cp-text-input
            controlId="register-password"
            type="password"
            formControlName="password"
            autocomplete="new-password"
            [showPasswordToggle]="true"
            [invalid]="hasFieldIssue('password')"
          />
        </cp-form-field>

        <cp-form-field
          labelKey="auth.fields.passwordConfirmation"
          controlId="register-password-confirmation"
          [required]="true"
          [errorKey]="clientErrorKey('passwordConfirmation')"
          [errorText]="serverError('passwordConfirmation')"
        >
          <cp-text-input
            controlId="register-password-confirmation"
            type="password"
            formControlName="passwordConfirmation"
            autocomplete="new-password"
            [showPasswordToggle]="true"
            [invalid]="hasFieldIssue('passwordConfirmation')"
          />
        </cp-form-field>

        <cp-button variant="primary" type="submit" [busy]="busy()" [disabled]="form.invalid">
          {{ 'auth.register.submit' | transloco }}
        </cp-button>
      </form>

      <p class="cp-auth-page__switch">
        {{ 'auth.register.haveAccount' | transloco }}
        <cp-text-link routerLink="/sign-in">{{ 'shell.signIn' | transloco }}</cp-text-link>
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
  `,
})
export class RegisterPageComponent {
  private readonly fb = inject(FormBuilder);
  private readonly api = inject(ApiClient);
  private readonly session = inject(SessionService);
  private readonly router = inject(Router);
  private readonly errors = inject(ErrorMapper);

  readonly busy = signal(false);
  readonly formErrorKey = signal<string | null>(null);
  private readonly fieldErrors = signal<Record<string, string[]> | null>(null);

  private readonly limits = this.session.limits();

  readonly form = this.fb.nonNullable.group(
    {
      displayName: ['', [Validators.required, displayNameValidator()]],
      email: ['', [Validators.required, emailValidator()]],
      password: [
        '',
        [
          Validators.required,
          passwordRuleValidator(
            this.limits?.passwordMinLength ?? 10,
            this.limits?.passwordMaxLength ?? 72,
            this.limits?.passwordMaxUtf8Bytes ?? 72,
          ),
        ],
      ],
      passwordConfirmation: ['', Validators.required],
    },
    { validators: passwordMatchValidator('password', 'passwordConfirmation') },
  );

  hasFieldIssue(field: string): boolean {
    return !!this.clientErrorKey(field) || !!this.serverError(field);
  }

  clientErrorKey(field: string): string | null {
    const control = this.form.get(field);
    if (!control || (!control.touched && !control.dirty) || !control.errors) {
      if (
        field === 'passwordConfirmation' &&
        this.form.hasError('passwordMatch') &&
        control?.touched
      ) {
        return 'auth.errors.passwordMatch';
      }
      return null;
    }
    if (control.errors['displayName']) {
      return 'auth.errors.displayName';
    }
    if (control.errors['email']) {
      return 'auth.errors.email';
    }
    if (control.errors['passwordRule']) {
      return 'auth.errors.passwordRule';
    }
    if (
      control.errors['passwordMatch'] ||
      (field === 'passwordConfirmation' && control.errors['required'])
    ) {
      return 'auth.errors.passwordMatch';
    }
    if (control.errors['required']) {
      return field === 'displayName'
        ? 'auth.errors.displayName'
        : field === 'email'
          ? 'auth.errors.email'
          : 'auth.errors.passwordRule';
    }
    return null;
  }

  serverError(field: string): string | null {
    return this.errors.fieldMessageFrom(this.fieldErrors(), field);
  }

  async submit(): Promise<void> {
    this.form.markAllAsTouched();
    this.formErrorKey.set(null);
    this.fieldErrors.set(null);
    if (this.form.invalid || this.busy()) {
      return;
    }

    this.busy.set(true);
    try {
      const value = this.form.getRawValue();
      await firstValueFrom(
        this.api.register(
          {
            displayName: value.displayName.trim(),
            email: value.email.trim(),
            password: value.password,
            passwordConfirmation: value.passwordConfirmation,
          },
          inlineErrorContext(),
        ),
      );
      await this.router.navigate(['/sign-in'], { state: { fromRegistration: true } });
    } catch (error) {
      if (error instanceof ApiProblemError) {
        this.fieldErrors.set(error.problem.errors ?? null);
        if (!error.problem.errors || Object.keys(error.problem.errors).length === 0) {
          this.formErrorKey.set('auth.errors.generic');
        }
      } else {
        this.formErrorKey.set('auth.errors.generic');
      }
    } finally {
      this.busy.set(false);
    }
  }
}
