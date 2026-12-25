import { ChangeDetectionStrategy, Component, inject, input, output, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule } from '@angular/forms';
import { Router } from '@angular/router';
import { TranslocoPipe } from '@jsverse/transloco';
import { firstValueFrom } from 'rxjs';
import { ApiClient } from '../../core/api/api-client';
import { SessionService } from '../../core/session/session.service';
import { ApiProblemError } from '../../core/contracts/problem';
import {
  inlineErrorContext,
  navigateUnhandledProblem,
} from '../../core/interceptors/problem.interceptor';
import { CpButtonComponent } from '../../shared/actions/cp-button.component';
import { CpMessageBannerComponent } from '../../shared/feedback/cp-message-banner.component';
import { CpFormFieldComponent } from '../../shared/forms/cp-form-field.component';
import { CpTextareaComponent } from '../../shared/forms/cp-textarea.component';
import { utf16Length } from '../../shared/forms/utf16-length';
import { CpActionPanelComponent } from '../../shared/lifecycle/cp-action-panel.component';
import { ImageUploaderComponent } from '../../shared/media/cp-image-uploader.component';

/** Officer start / progress / resolve panels (IMP-147). */
@Component({
  selector: 'cp-officer-action-panels',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [
    ReactiveFormsModule,
    TranslocoPipe,
    CpActionPanelComponent,
    CpButtonComponent,
    CpMessageBannerComponent,
    CpFormFieldComponent,
    CpTextareaComponent,
    ImageUploaderComponent,
  ],
  templateUrl: './officer-action-panels.component.html',
  styleUrl: './officer-action-panels.component.css',
})
export class OfficerActionPanelsComponent {
  private readonly api = inject(ApiClient);
  private readonly fb = inject(FormBuilder);
  private readonly router = inject(Router);
  private readonly session = inject(SessionService);

  readonly complaintId = input.required<number>();
  readonly actions = input<string[]>([]);

  readonly refreshed = output<void>();

  readonly busy = signal<'start' | 'progress' | 'resolve' | null>(null);
  readonly inlineErrorKey = signal<string | null>(null);
  readonly startError = signal<string | null>(null);
  readonly progressError = signal<string | null>(null);
  readonly resolveNoteError = signal<string | null>(null);
  readonly photoError = signal<string | null>(null);
  readonly photo = signal<File | null>(null);

  readonly startForm = this.fb.nonNullable.group({ note: [''] });
  readonly progressForm = this.fb.nonNullable.group({ note: [''] });
  readonly resolveForm = this.fb.nonNullable.group({ note: [''] });

  canResolve(): boolean {
    return this.actions().includes('resolve');
  }

  onPhoto(file: File | null): void {
    this.photo.set(file);
    this.photoError.set(null);
  }

  async start(): Promise<void> {
    this.startError.set(null);
    this.inlineErrorKey.set(null);
    const note = this.startForm.controls.note.value.trim();
    if (!this.noteValid(note)) {
      this.startError.set('errors.NOTE_REQUIRED_UPDATE');
      return;
    }
    this.busy.set('start');
    try {
      await firstValueFrom(this.api.startComplaint(this.complaintId(), note, inlineErrorContext()));
      this.startForm.reset({ note: '' });
      this.refreshed.emit();
    } catch (error) {
      this.handleActionError(error);
    } finally {
      this.busy.set(null);
    }
  }

  async progress(): Promise<void> {
    this.progressError.set(null);
    this.inlineErrorKey.set(null);
    const note = this.progressForm.controls.note.value.trim();
    if (!this.noteValid(note)) {
      this.progressError.set('errors.NOTE_REQUIRED_UPDATE');
      return;
    }
    this.busy.set('progress');
    try {
      await firstValueFrom(
        this.api.progressComplaint(this.complaintId(), note, inlineErrorContext()),
      );
      this.progressForm.reset({ note: '' });
      this.refreshed.emit();
    } catch (error) {
      this.handleActionError(error);
    } finally {
      this.busy.set(null);
    }
  }

  async resolve(): Promise<void> {
    this.resolveNoteError.set(null);
    this.photoError.set(null);
    this.inlineErrorKey.set(null);
    const note = this.resolveForm.controls.note.value.trim();
    if (!this.noteValid(note)) {
      this.resolveNoteError.set('errors.NOTE_REQUIRED_UPDATE');
      return;
    }
    const photo = this.photo();
    if (!photo) {
      this.photoError.set('errors.PHOTO_MISSING');
      return;
    }
    this.busy.set('resolve');
    try {
      const form = new FormData();
      form.append('note', note);
      form.append('photo', photo, photo.name);
      await firstValueFrom(
        this.api.resolveComplaint(this.complaintId(), form, inlineErrorContext()),
      );
      this.resolveForm.reset({ note: '' });
      this.photo.set(null);
      this.refreshed.emit();
    } catch (error) {
      this.handleActionError(error);
    } finally {
      this.busy.set(null);
    }
  }

  private noteValid(note: string): boolean {
    const length = utf16Length(note);
    const limits = this.session.limits();
    const min = limits?.noteMinLength ?? 5;
    const max = limits?.noteMaxLength ?? 1000;
    return length >= min && length <= max;
  }

  private handleActionError(error: unknown): void {
    if (error instanceof ApiProblemError) {
      if (
        error.problem.code === 'STATUS_CONFLICT' ||
        error.problem.code === 'REPORT_NOT_AVAILABLE' ||
        error.problem.code === 'REPORT_NOT_FOUND' ||
        error.problem.code === 'ROLE_NOT_ALLOWED'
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
