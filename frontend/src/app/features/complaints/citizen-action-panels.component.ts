import { ChangeDetectionStrategy, Component, inject, input, output, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { TranslocoPipe } from '@jsverse/transloco';
import { firstValueFrom } from 'rxjs';
import { ApiClient } from '../../core/api/api-client';
import { ApiProblemError } from '../../core/contracts/problem';
import { CpButtonComponent } from '../../shared/actions/cp-button.component';
import { CpDialogComponent } from '../../shared/feedback/cp-dialog.component';
import { CpMessageBannerComponent } from '../../shared/feedback/cp-message-banner.component';
import { CpFormFieldComponent } from '../../shared/forms/cp-form-field.component';
import { CpTextareaComponent } from '../../shared/forms/cp-textarea.component';
import { CpActionPanelComponent } from '../../shared/lifecycle/cp-action-panel.component';
import { utf16Length } from '../../shared/forms/utf16-length';

/**
 * Citizen confirm / reopen / delete panels (IMP-128).
 * `deleted` is emitted only after the API confirms the delete; the parent then
 * applies the AF-01 destination. A failed delete stays on the page with an error.
 */
@Component({
  selector: 'cp-citizen-action-panels',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [
    ReactiveFormsModule,
    TranslocoPipe,
    CpActionPanelComponent,
    CpButtonComponent,
    CpDialogComponent,
    CpMessageBannerComponent,
    CpFormFieldComponent,
    CpTextareaComponent,
  ],
  template: `
    @if (inlineErrorKey(); as err) {
      <cp-message-banner tone="error" [bodyKey]="err" />
    }
    @if (successKey(); as ok) {
      <cp-message-banner tone="success" [bodyKey]="ok" />
    }

    <cp-action-panel
      actionId="confirm"
      [actions]="actions()"
      titleKey="actions.confirmTitle"
      explanationKey="actions.confirmExplain"
    >
      <cp-button panelActions variant="primary" [busy]="busy() === 'confirm'" (click)="confirm()">
        {{ 'actions.confirmClose' | transloco }}
      </cp-button>
    </cp-action-panel>

    <cp-action-panel
      actionId="reopen"
      [actions]="actions()"
      titleKey="actions.reopenTitle"
      explanationKey="actions.reopenExplain"
    >
      <div [formGroup]="reopenForm">
        <cp-form-field
          labelKey="actions.reopenReason"
          controlId="citizen-reopen-reason"
          [required]="true"
          [errorKey]="reopenError()"
        >
          <cp-textarea controlId="citizen-reopen-reason" formControlName="note" />
        </cp-form-field>
      </div>
      <cp-button
        panelActions
        type="button"
        variant="primary"
        [busy]="busy() === 'reopen'"
        (click)="reopen()"
      >
        {{ 'actions.reopenSubmit' | transloco }}
      </cp-button>
    </cp-action-panel>

    <cp-action-panel
      actionId="delete"
      [actions]="actions()"
      titleKey="actions.deleteTitle"
      explanationKey="actions.deleteExplain"
    >
      <cp-button
        panelActions
        variant="danger"
        [busy]="busy() === 'delete'"
        (click)="openDeleteDialog()"
      >
        {{ 'actions.deleteSubmit' | transloco }}
      </cp-button>
    </cp-action-panel>

    <cp-dialog
      [open]="deleteOpen()"
      titleKey="dialogs.deleteTitle"
      bodyKey="dialogs.deleteBody"
      confirmLabelKey="actions.deleteSubmit"
      cancelLabelKey="dialogs.cancel"
      [destructive]="true"
      [confirmBusy]="busy() === 'delete'"
      (confirmed)="deleteConfirmed()"
      (cancelled)="deleteOpen.set(false)"
      (openChange)="deleteOpen.set($event)"
    />
  `,
  styles: `
    :host {
      display: flex;
      flex-direction: column;
      gap: var(--cp-space-4);
    }
  `,
})
export class CitizenActionPanelsComponent {
  private readonly api = inject(ApiClient);
  private readonly fb = inject(FormBuilder);

  readonly complaintId = input.required<number>();
  readonly actions = input<string[]>([]);

  readonly refreshed = output<void>();
  readonly deleted = output<void>();

  readonly busy = signal<'confirm' | 'reopen' | 'delete' | null>(null);
  readonly deleteOpen = signal(false);
  readonly inlineErrorKey = signal<string | null>(null);
  readonly successKey = signal<string | null>(null);
  readonly reopenError = signal<string | null>(null);

  readonly reopenForm = this.fb.nonNullable.group({
    note: ['', [Validators.required]],
  });

  async confirm(): Promise<void> {
    this.inlineErrorKey.set(null);
    this.busy.set('confirm');
    try {
      await firstValueFrom(this.api.confirmComplaint(this.complaintId()));
      this.successKey.set('actions.confirmSuccess');
      this.refreshed.emit();
    } catch (error) {
      this.handleActionError(error);
    } finally {
      this.busy.set(null);
    }
  }

  async reopen(): Promise<void> {
    this.reopenError.set(null);
    this.inlineErrorKey.set(null);
    const note = this.reopenForm.controls.note.value.trim();
    const length = utf16Length(note);
    if (length < 5 || length > 1000) {
      this.reopenError.set('actions.reopenReasonInvalid');
      return;
    }
    this.busy.set('reopen');
    try {
      await firstValueFrom(this.api.reopenComplaint(this.complaintId(), note));
      this.successKey.set('actions.reopenSuccess');
      this.reopenForm.reset({ note: '' });
      this.refreshed.emit();
    } catch (error) {
      this.handleActionError(error);
    } finally {
      this.busy.set(null);
    }
  }

  openDeleteDialog(): void {
    this.deleteOpen.set(true);
  }

  async deleteConfirmed(): Promise<void> {
    this.inlineErrorKey.set(null);
    this.busy.set('delete');
    try {
      await firstValueFrom(this.api.deleteComplaint(this.complaintId()));
      this.deleteOpen.set(false);
      this.deleted.emit();
    } catch (error) {
      this.deleteOpen.set(false);
      this.handleActionError(error, 'actions.deleteFailed');
    } finally {
      this.busy.set(null);
    }
  }

  private handleActionError(error: unknown, failureKey = 'actions.actionFailed'): void {
    if (error instanceof ApiProblemError) {
      // Leave STATUS_CONFLICT for SCR-17 via the interceptor.
      if (
        error.problem.code === 'STATUS_CONFLICT' ||
        error.problem.code === 'ASSIGN_STATUS_CONFLICT' ||
        error.problem.code === 'REJECT_STATUS_CONFLICT'
      ) {
        return;
      }
      this.inlineErrorKey.set(failureKey);
      return;
    }
    this.inlineErrorKey.set(failureKey);
  }
}
