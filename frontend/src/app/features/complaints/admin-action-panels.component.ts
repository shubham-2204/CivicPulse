import {
  ChangeDetectionStrategy,
  Component,
  computed,
  effect,
  inject,
  input,
  output,
  signal,
  untracked,
} from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormBuilder, ReactiveFormsModule } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { TranslocoPipe } from '@jsverse/transloco';
import { catchError, EMPTY, firstValueFrom, map, switchMap } from 'rxjs';
import { ApiClient } from '../../core/api/api-client';
import type { OfficerListItem } from '../../core/contracts/admin';
import type { CatalogueView } from '../../core/contracts/catalogue';
import { ApiProblemError } from '../../core/contracts/problem';
import {
  inlineErrorContext,
  navigateUnhandledProblem,
} from '../../core/interceptors/problem.interceptor';
import { CpButtonComponent } from '../../shared/actions/cp-button.component';
import { CpMessageBannerComponent } from '../../shared/feedback/cp-message-banner.component';
import { CpFormFieldComponent } from '../../shared/forms/cp-form-field.component';
import { CpSelectComponent, type CpSelectOption } from '../../shared/forms/cp-select.component';
import { CpTextareaComponent } from '../../shared/forms/cp-textarea.component';
import { utf16Length } from '../../shared/forms/utf16-length';
import { CpActionPanelComponent } from '../../shared/lifecycle/cp-action-panel.component';

/** Administrator assign / reassign / reject panels (IMP-138). */
@Component({
  selector: 'cp-admin-action-panels',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [
    ReactiveFormsModule,
    RouterLink,
    TranslocoPipe,
    CpActionPanelComponent,
    CpButtonComponent,
    CpMessageBannerComponent,
    CpFormFieldComponent,
    CpSelectComponent,
    CpTextareaComponent,
  ],
  template: `
    @if (inlineErrorKey(); as err) {
      <cp-message-banner tone="error" [bodyKey]="err" />
    }

    @if (canAssign()) {
      <section class="cp-action-panel-host">
        <h3 class="cp-admin-assign__title">{{ 'actions.assignTitle' | transloco }}</h3>
        <div [formGroup]="assignForm">
          <cp-form-field
            labelKey="actions.department"
            controlId="admin-assign-department"
            [required]="true"
          >
            <cp-select
              controlId="admin-assign-department"
              formControlName="departmentId"
              [options]="departmentOptions()"
            />
          </cp-form-field>
          @if (noEnabledOfficer()) {
            <p>{{ 'actions.noEnabledOfficer' | transloco }}</p>
            <a routerLink="/admin/officers">{{ 'actions.officersLink' | transloco }}</a>
          } @else {
            <cp-form-field
              labelKey="actions.officer"
              controlId="admin-assign-officer"
              [required]="true"
              [errorKey]="officerError()"
            >
              <select
                id="admin-assign-officer"
                class="cp-admin-assign__officer"
                [formControl]="assignForm.controls.officerId"
              >
                <option value="">{{ 'forms.choose' | transloco }}</option>
                @for (officer of officers(); track officer.id) {
                  <option [value]="officer.id">{{ officer.displayName }}</option>
                }
              </select>
            </cp-form-field>
            <cp-form-field
              labelKey="actions.assignReason"
              controlId="admin-assign-reason"
              [required]="true"
              [errorKey]="assignError()"
            >
              <cp-textarea controlId="admin-assign-reason" formControlName="note" />
            </cp-form-field>
          }
        </div>
        @if (!noEnabledOfficer()) {
          <cp-button variant="primary" [busy]="busy() === 'assign'" (click)="assign()">
            {{ 'actions.assignSubmit' | transloco }}
          </cp-button>
        }
      </section>
    }

    <cp-action-panel
      actionId="reject"
      [actions]="actions()"
      titleKey="actions.rejectTitle"
      explanationKey="actions.rejectExplain"
    >
      <div [formGroup]="rejectForm">
        <cp-form-field
          labelKey="actions.rejectReason"
          controlId="admin-reject-reason"
          [required]="true"
          [errorKey]="rejectError()"
        >
          <cp-textarea controlId="admin-reject-reason" formControlName="note" />
        </cp-form-field>
      </div>
      <cp-button panelActions variant="danger" [busy]="busy() === 'reject'" (click)="reject()">
        {{ 'actions.rejectSubmit' | transloco }}
      </cp-button>
    </cp-action-panel>
  `,
  styles: `
    :host {
      display: flex;
      flex-direction: column;
      gap: var(--cp-space-4);
    }
    .cp-action-panel-host {
      display: flex;
      flex-direction: column;
      gap: var(--cp-space-3);
      padding: var(--cp-space-4);
      border: var(--cp-border-width-1) solid var(--cp-color-border-subtle);
      border-radius: var(--cp-radius-md);
      background: var(--cp-color-bg-surface);
    }
    .cp-admin-assign__title {
      margin: 0;
      font-size: var(--cp-font-size-h3);
    }
    .cp-admin-assign__officer {
      width: 100%;
      min-height: 2.5rem;
    }
  `,
})
export class AdminActionPanelsComponent {
  private readonly api = inject(ApiClient);
  private readonly fb = inject(FormBuilder);
  private readonly router = inject(Router);

  readonly complaintId = input.required<number>();
  readonly departmentId = input.required<number>();
  readonly actions = input<string[]>([]);

  readonly refreshed = output<void>();

  readonly busy = signal<'assign' | 'reject' | null>(null);
  readonly inlineErrorKey = signal<string | null>(null);
  readonly assignError = signal<string | null>(null);
  readonly officerError = signal<string | null>(null);
  readonly rejectError = signal<string | null>(null);
  readonly catalogue = signal<CatalogueView | null>(null);
  readonly officers = signal<OfficerListItem[]>([]);
  readonly officersReady = signal(false);

  readonly assignForm = this.fb.nonNullable.group({
    departmentId: [''],
    officerId: [''],
    note: [''],
  });

  readonly rejectForm = this.fb.nonNullable.group({
    note: [''],
  });

  readonly canAssign = computed(
    () => this.actions().includes('assign') || this.actions().includes('reassign'),
  );

  readonly departmentOptions = computed((): CpSelectOption[] => {
    const catalogue = this.catalogue();
    if (!catalogue) {
      return [];
    }
    return catalogue.departments
      .filter((department) => department.enabled)
      .map((department) => ({
        value: String(department.id),
        labelKey: `catalogue.departments.${department.code}`,
      }));
  });

  readonly noEnabledOfficer = computed(
    () => this.canAssign() && this.officersReady() && this.officers().length === 0,
  );

  constructor() {
    effect(() => {
      const allowed = this.canAssign();
      const departmentId = this.departmentId();
      if (allowed) {
        untracked(() => {
          void this.prepareAssign(departmentId);
        });
      }
    });

    this.assignForm.controls.departmentId.valueChanges
      .pipe(
        takeUntilDestroyed(),
        switchMap((value) => {
          const id = Number(value);
          if (Number.isFinite(id) && id > 0) {
            return this.loadOfficers(id).pipe(catchError(() => EMPTY));
          }
          return EMPTY;
        }),
      )
      .subscribe();
  }

  async assign(): Promise<void> {
    this.assignError.set(null);
    this.officerError.set(null);
    this.inlineErrorKey.set(null);
    const departmentId = Number(this.assignForm.controls.departmentId.value);
    const officerId = Number(this.assignForm.controls.officerId.value);
    const note = this.assignForm.controls.note.value.trim();
    if (!Number.isFinite(departmentId) || departmentId <= 0) {
      this.inlineErrorKey.set('errors.DEPARTMENT_INVALID');
      return;
    }
    if (!Number.isFinite(officerId) || officerId <= 0) {
      this.officerError.set('errors.OFFICER_INVALID');
      return;
    }
    const length = utf16Length(note);
    if (length < 5 || length > 1000) {
      this.assignError.set('errors.NOTE_REQUIRED_REASON');
      return;
    }
    this.busy.set('assign');
    try {
      await firstValueFrom(
        this.api.assignComplaint(
          this.complaintId(),
          { departmentId, officerId, note },
          inlineErrorContext(),
        ),
      );
      this.assignForm.patchValue({ note: '' });
      this.refreshed.emit();
    } catch (error) {
      this.handleActionError(error);
    } finally {
      this.busy.set(null);
    }
  }

  async reject(): Promise<void> {
    this.rejectError.set(null);
    this.inlineErrorKey.set(null);
    const note = this.rejectForm.controls.note.value.trim();
    const length = utf16Length(note);
    if (length < 5 || length > 1000) {
      this.rejectError.set('errors.NOTE_REQUIRED_REASON');
      return;
    }
    this.busy.set('reject');
    try {
      await firstValueFrom(
        this.api.rejectComplaint(this.complaintId(), note, inlineErrorContext()),
      );
      this.rejectForm.reset({ note: '' });
      this.refreshed.emit();
    } catch (error) {
      this.handleActionError(error);
    } finally {
      this.busy.set(null);
    }
  }

  private async prepareAssign(departmentId: number): Promise<void> {
    try {
      if (!this.catalogue()) {
        this.catalogue.set(await firstValueFrom(this.api.getCatalogue()));
      }
      if (!this.assignForm.controls.departmentId.value) {
        this.assignForm.controls.departmentId.setValue(String(departmentId), { emitEvent: false });
      }
      await firstValueFrom(
        this.loadOfficers(Number(this.assignForm.controls.departmentId.value) || departmentId),
      );
    } catch {
      this.inlineErrorKey.set('actions.actionFailed');
    }
  }

  private loadOfficers(departmentId: number) {
    this.officersReady.set(false);
    return this.api.listOfficers({ departmentId, enabled: true }).pipe(
      map((result) => {
        this.officers.set(result.items);
        this.officersReady.set(true);
        this.assignForm.controls.officerId.setValue('');
        return null;
      }),
    );
  }

  private handleActionError(error: unknown): void {
    if (error instanceof ApiProblemError) {
      if (
        error.problem.code === 'STATUS_CONFLICT' ||
        error.problem.code === 'ASSIGN_STATUS_CONFLICT' ||
        error.problem.code === 'REJECT_STATUS_CONFLICT'
      ) {
        navigateUnhandledProblem(this.router, error);
        return;
      }
      if (
        error.problem.code === 'REPORT_NOT_AVAILABLE' ||
        error.problem.code === 'REPORT_NOT_FOUND' ||
        error.problem.code === 'ROLE_NOT_ALLOWED' ||
        error.problem.status === 413 ||
        error.problem.status === 503 ||
        error.problem.status === 500
      ) {
        navigateUnhandledProblem(this.router, error);
        return;
      }
      if (error.problem.code) {
        this.inlineErrorKey.set(`errors.${error.problem.code}`);
        return;
      }
      navigateUnhandledProblem(this.router, error);
    }
    this.inlineErrorKey.set('actions.actionFailed');
  }
}
