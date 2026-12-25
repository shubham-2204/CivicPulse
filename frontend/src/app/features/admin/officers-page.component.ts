import {
  ChangeDetectionStrategy,
  Component,
  OnInit,
  computed,
  inject,
  signal,
} from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { TranslocoPipe } from '@jsverse/transloco';
import { firstValueFrom } from 'rxjs';
import { ApiClient } from '../../core/api/api-client';
import type { OfficerListItem } from '../../core/contracts/admin';
import type { CatalogueView } from '../../core/contracts/catalogue';
import { ApiProblemError } from '../../core/contracts/problem';
import { ErrorMapper } from '../../core/errors/error-mapper';
import { inlineErrorContext } from '../../core/interceptors/problem.interceptor';
import { CpPageHeaderComponent } from '../../shared/display/cp-page-header.component';
import { CpButtonComponent } from '../../shared/actions/cp-button.component';
import { CpCardComponent } from '../../shared/display/cp-card.component';
import { CpDialogComponent } from '../../shared/feedback/cp-dialog.component';
import { CpEmptyStateComponent } from '../../shared/feedback/cp-empty-state.component';
import { CpLoadingIndicatorComponent } from '../../shared/feedback/cp-loading-indicator.component';
import { CpMessageBannerComponent } from '../../shared/feedback/cp-message-banner.component';
import { CpFormFieldComponent } from '../../shared/forms/cp-form-field.component';
import { CpSelectComponent, type CpSelectOption } from '../../shared/forms/cp-select.component';
import { emailValidator, passwordRuleValidator } from '../../shared/forms/form-validators';
import { CpTextInputComponent } from '../../shared/forms/cp-text-input.component';
import { CpTagComponent } from '../../shared/labels/cp-tag.component';

function officerNameValidator() {
  return (control: { value: unknown }) => {
    const value = typeof control.value === 'string' ? control.value.trim() : '';
    if (value.length < 2 || value.length > 80) {
      return { officerName: true };
    }
    return null;
  };
}

/** SCR-13 Officers (IMP-136). */
@Component({
  selector: 'cp-officers-page',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [
    ReactiveFormsModule,
    TranslocoPipe,
    CpPageHeaderComponent,
    CpCardComponent,
    CpButtonComponent,
    CpTagComponent,
    CpFormFieldComponent,
    CpTextInputComponent,
    CpSelectComponent,
    CpEmptyStateComponent,
    CpLoadingIndicatorComponent,
    CpMessageBannerComponent,
    CpDialogComponent,
  ],
  template: `
    <section class="cp-officers">
      <cp-page-header titleKey="officers.title" descriptionKey="officers.description" />

      @if (noticeKey(); as notice) {
        <cp-message-banner tone="success" [bodyKey]="notice" />
      }
      @if (errorKey(); as err) {
        <cp-message-banner tone="error" [bodyKey]="err" />
      }

      <div class="cp-officers__layout">
        <div class="cp-officers__list">
          @if (loading()) {
            <cp-loading-indicator />
          } @else if (items().length === 0) {
            <cp-empty-state messageKey="officers.empty" />
          } @else {
            <ul class="cp-officers__rows">
              @for (officer of items(); track officer.id) {
                <li>
                  <cp-card>
                    <div class="cp-officers__row">
                      <div>
                        <h3 class="cp-officers__name">{{ officer.displayName }}</h3>
                        <p class="cp-officers__meta">{{ officer.email }}</p>
                        <p class="cp-officers__meta">
                          @if (departmentLabelKey(officer); as deptKey) {
                            {{ deptKey | transloco }}
                          } @else {
                            {{ officer.department.name }}
                          }
                        </p>
                      </div>
                      <div class="cp-officers__actions">
                        <cp-tag
                          [labelKey]="officer.enabled ? 'tags.enabled' : 'tags.disabled'"
                          [icon]="officer.enabled ? 'check' : 'close'"
                        />
                        @if (officer.enabled) {
                          <cp-button
                            variant="secondary"
                            [ariaLabel]="
                              'officers.disableNamed' | transloco: { name: officer.displayName }
                            "
                            (click)="askDisable(officer)"
                          >
                            {{ 'officers.disable' | transloco }}
                          </cp-button>
                        } @else {
                          <cp-button
                            variant="secondary"
                            [ariaLabel]="
                              'officers.enableNamed' | transloco: { name: officer.displayName }
                            "
                            (click)="askEnable(officer)"
                          >
                            {{ 'officers.enable' | transloco }}
                          </cp-button>
                        }
                      </div>
                    </div>
                  </cp-card>
                </li>
              }
            </ul>
          }
        </div>

        <cp-card>
          <h2 class="cp-officers__form-title">{{ 'officers.createTitle' | transloco }}</h2>
          <form class="cp-officers__form" [formGroup]="form" (ngSubmit)="create()">
            <cp-form-field
              labelKey="auth.fields.displayName"
              controlId="officer-display-name"
              [required]="true"
              [errorKey]="clientErrorKey('displayName')"
              [errorText]="serverError('displayName')"
            >
              <cp-text-input
                controlId="officer-display-name"
                formControlName="displayName"
                autocomplete="name"
                [invalid]="hasFieldIssue('displayName')"
              />
            </cp-form-field>

            <cp-form-field
              labelKey="auth.fields.email"
              controlId="officer-email"
              [required]="true"
              [errorKey]="clientErrorKey('email') ?? serverErrorKey('email')"
              [errorText]="serverError('email')"
            >
              <cp-text-input
                controlId="officer-email"
                type="email"
                formControlName="email"
                autocomplete="email"
                [invalid]="hasFieldIssue('email')"
              />
            </cp-form-field>

            <cp-form-field
              labelKey="auth.fields.password"
              controlId="officer-password"
              hintKey="auth.hints.password"
              [required]="true"
              [errorKey]="clientErrorKey('password') ?? serverErrorKey('password')"
              [errorText]="serverError('password')"
            >
              <cp-text-input
                controlId="officer-password"
                type="password"
                formControlName="password"
                autocomplete="new-password"
                [invalid]="hasFieldIssue('password')"
              />
            </cp-form-field>

            <cp-form-field
              labelKey="officers.department"
              controlId="officer-department"
              [required]="true"
              [errorKey]="clientErrorKey('departmentId')"
              [errorText]="serverError('departmentId')"
            >
              <cp-select
                controlId="officer-department"
                formControlName="departmentId"
                [options]="departmentOptions()"
                placeholderKey="forms.choose"
                [invalid]="hasFieldIssue('departmentId')"
              />
            </cp-form-field>

            <cp-button type="submit" variant="primary" [busy]="creating()">
              {{ 'officers.create' | transloco }}
            </cp-button>
          </form>
        </cp-card>
      </div>

      <cp-dialog
        [open]="pending() !== null"
        [titleKey]="pending()?.enable ? 'officers.enableTitle' : 'officers.disableTitle'"
        [bodyKey]="pending()?.enable ? 'officers.enableBody' : 'officers.disableBody'"
        [confirmLabelKey]="pending()?.enable ? 'officers.enable' : 'officers.disable'"
        cancelLabelKey="dialogs.cancel"
        [destructive]="pending()?.enable === false"
        [confirmBusy]="toggling()"
        (confirmed)="confirmToggle()"
        (cancelled)="pending.set(null)"
        (openChange)="onDialogOpen($event)"
      />
    </section>
  `,
  styles: `
    .cp-officers {
      max-width: var(--cp-container-wide, 80rem);
      margin: 0 auto;
      display: flex;
      flex-direction: column;
      gap: var(--cp-space-4);
    }
    .cp-officers__layout {
      display: grid;
      grid-template-columns: minmax(0, 1fr) 22rem;
      gap: var(--cp-space-4);
      align-items: start;
    }
    .cp-officers__rows {
      list-style: none;
      margin: 0;
      padding: 0;
      display: flex;
      flex-direction: column;
      gap: var(--cp-space-3);
    }
    .cp-officers__row {
      display: flex;
      flex-wrap: wrap;
      justify-content: space-between;
      gap: var(--cp-space-3);
    }
    .cp-officers__name,
    .cp-officers__form-title {
      margin: 0;
    }
    .cp-officers__meta {
      margin: var(--cp-space-1) 0 0;
      color: var(--cp-color-text-secondary);
    }
    .cp-officers__actions {
      display: flex;
      flex-wrap: wrap;
      gap: var(--cp-space-2);
      align-items: center;
    }
    .cp-officers__form {
      display: flex;
      flex-direction: column;
      gap: var(--cp-space-3);
      margin-top: var(--cp-space-3);
    }
    @media (max-width: 55.99rem) {
      .cp-officers__layout {
        grid-template-columns: 1fr;
      }
    }
  `,
})
export class OfficersPageComponent implements OnInit {
  private readonly api = inject(ApiClient);
  private readonly fb = inject(FormBuilder);
  private readonly errors = inject(ErrorMapper);

  readonly loading = signal(true);
  readonly creating = signal(false);
  readonly toggling = signal(false);
  readonly items = signal<OfficerListItem[]>([]);
  readonly catalogue = signal<CatalogueView | null>(null);
  readonly noticeKey = signal<string | null>(null);
  readonly errorKey = signal<string | null>(null);
  readonly submitted = signal(false);
  readonly serverErrors = signal<Record<string, string[]>>({});
  readonly pending = signal<{ officer: OfficerListItem; enable: boolean } | null>(null);

  readonly form = this.fb.nonNullable.group({
    displayName: ['', [Validators.required, officerNameValidator()]],
    email: ['', [Validators.required, emailValidator()]],
    password: ['', [Validators.required, passwordRuleValidator(10, 72, 72)]],
    departmentId: ['', Validators.required],
  });

  readonly departmentOptions = computed<CpSelectOption[]>(() =>
    (this.catalogue()?.departments ?? [])
      .filter((department) => department.enabled)
      .map((department) => ({
        value: String(department.id),
        labelKey: `catalogue.departments.${department.code}`,
      })),
  );

  ngOnInit(): void {
    void this.reload();
  }

  clientErrorKey(field: string): string | null {
    if (!this.submitted()) {
      return null;
    }
    const control = this.form.get(field);
    if (!control || control.valid) {
      return null;
    }
    if (field === 'displayName') {
      return 'officers.errors.displayName';
    }
    if (field === 'email') {
      return 'auth.errors.email';
    }
    if (field === 'password') {
      return 'auth.errors.passwordRule';
    }
    return 'officers.errors.department';
  }

  serverError(field: string): string | null {
    const raw = this.serverErrors()?.[field]?.[0];
    if (!raw) {
      return null;
    }
    if (raw === 'EMAIL_ALREADY_REGISTERED') {
      return null;
    }
    if (raw === 'PASSWORD_RULE') {
      return null;
    }
    return this.errors.fieldMessage(raw);
  }

  serverErrorKey(field: string): string | null {
    const raw = this.serverErrors()?.[field]?.[0];
    if (raw === 'EMAIL_ALREADY_REGISTERED') {
      return 'errors.EMAIL_ALREADY_REGISTERED';
    }
    if (raw === 'PASSWORD_RULE') {
      return 'errors.PASSWORD_RULE';
    }
    return null;
  }

  departmentLabelKey(officer: OfficerListItem): string | null {
    const match = this.catalogue()?.departments.find(
      (department) => department.id === officer.department.id,
    );
    return match ? `catalogue.departments.${match.code}` : null;
  }

  hasFieldIssue(field: string): boolean {
    return (
      !!this.clientErrorKey(field) || !!this.serverError(field) || !!this.serverErrorKey(field)
    );
  }

  askEnable(officer: OfficerListItem): void {
    this.errorKey.set(null);
    this.pending.set({ officer, enable: true });
  }

  askDisable(officer: OfficerListItem): void {
    this.errorKey.set(null);
    this.pending.set({ officer, enable: false });
  }

  onDialogOpen(open: boolean): void {
    if (!open) {
      this.pending.set(null);
    }
  }

  async confirmToggle(): Promise<void> {
    const pending = this.pending();
    if (!pending) {
      return;
    }
    this.toggling.set(true);
    this.errorKey.set(null);
    try {
      const updated = pending.enable
        ? await firstValueFrom(this.api.enableOfficer(pending.officer.id, inlineErrorContext()))
        : await firstValueFrom(this.api.disableOfficer(pending.officer.id, inlineErrorContext()));
      this.items.set(this.items().map((item) => (item.id === updated.id ? updated : item)));
      this.noticeKey.set('officers.updated');
      this.pending.set(null);
    } catch (error) {
      if (error instanceof ApiProblemError) {
        if (error.problem.code === 'OFFICER_HAS_ACTIVE_WORK') {
          this.errorKey.set('errors.OFFICER_HAS_ACTIVE_WORK');
        } else if (error.problem.code === 'OFFICER_UNKNOWN') {
          this.errorKey.set('errors.OFFICER_UNKNOWN');
        } else {
          this.errorKey.set('officers.actionFailed');
        }
      } else {
        this.errorKey.set('officers.actionFailed');
      }
      this.pending.set(null);
    } finally {
      this.toggling.set(false);
    }
  }

  async create(): Promise<void> {
    this.submitted.set(true);
    this.serverErrors.set({});
    this.noticeKey.set(null);
    this.errorKey.set(null);
    if (this.form.invalid) {
      return;
    }

    this.creating.set(true);
    try {
      const value = this.form.getRawValue();
      const created = await firstValueFrom(
        this.api.createOfficer(
          {
            displayName: value.displayName.trim(),
            email: value.email.trim(),
            password: value.password,
            departmentId: Number(value.departmentId),
          },
          inlineErrorContext(),
        ),
      );
      this.items.set(
        [...this.items(), created].sort((a, b) => a.displayName.localeCompare(b.displayName)),
      );
      this.form.reset({ displayName: '', email: '', password: '', departmentId: '' });
      this.submitted.set(false);
      this.noticeKey.set('officers.created');
    } catch (error) {
      if (error instanceof ApiProblemError) {
        if (error.problem.code === 'VALIDATION_FAILED' && error.problem.errors) {
          this.serverErrors.set(error.problem.errors);
        } else if (error.problem.code === 'DEPARTMENT_INVALID') {
          this.errorKey.set('errors.DEPARTMENT_INVALID');
        } else {
          this.errorKey.set('officers.actionFailed');
        }
      } else {
        this.errorKey.set('officers.actionFailed');
      }
    } finally {
      this.creating.set(false);
    }
  }

  private async reload(): Promise<void> {
    this.loading.set(true);
    this.errorKey.set(null);
    try {
      const [officers, catalogue] = await Promise.all([
        firstValueFrom(this.api.listOfficers()),
        firstValueFrom(this.api.getCatalogue()),
      ]);
      this.items.set([...officers.items]);
      this.catalogue.set(catalogue);
    } catch {
      this.items.set([]);
      this.errorKey.set('officers.loadFailed');
    } finally {
      this.loading.set(false);
    }
  }
}
