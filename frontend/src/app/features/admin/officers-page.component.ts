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
import { SessionService } from '../../core/session/session.service';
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
  templateUrl: './officers-page.component.html',
  styleUrl: './officers-page.component.css',
})
export class OfficersPageComponent implements OnInit {
  private readonly api = inject(ApiClient);
  private readonly fb = inject(FormBuilder);
  private readonly errors = inject(ErrorMapper);
  private readonly session = inject(SessionService);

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
    password: [
      '',
      [
        Validators.required,
        passwordRuleValidator(
          this.session.limits()?.passwordMinLength ?? 10,
          this.session.limits()?.passwordMaxLength ?? 72,
          this.session.limits()?.passwordMaxUtf8Bytes ?? 72,
        ),
      ],
    ],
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
