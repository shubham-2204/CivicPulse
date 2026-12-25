import { ChangeDetectionStrategy, Component, inject, input, output, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { TranslocoPipe } from '@jsverse/transloco';
import { firstValueFrom } from 'rxjs';
import { ApiClient } from '../../core/api/api-client';
import { SessionService } from '../../core/session/session.service';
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
  templateUrl: './citizen-action-panels.component.html',
  styleUrl: './citizen-action-panels.component.css',
})
export class CitizenActionPanelsComponent {
  private readonly api = inject(ApiClient);
  private readonly fb = inject(FormBuilder);
  private readonly session = inject(SessionService);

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
    const limits = this.session.limits();
    const min = limits?.noteMinLength ?? 5;
    const max = limits?.noteMaxLength ?? 1000;
    if (length < min || length > max) {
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
