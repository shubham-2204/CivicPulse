import { ChangeDetectionStrategy, Component, inject, input, output, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule } from '@angular/forms';
import { Router } from '@angular/router';
import { TranslocoPipe } from '@jsverse/transloco';
import { firstValueFrom } from 'rxjs';
import { ApiClient } from '../../core/api/api-client';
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
  template: `
    @if (inlineErrorKey(); as err) {
      <cp-message-banner tone="error" [bodyKey]="err" />
    }

    <cp-action-panel
      actionId="start"
      [actions]="actions()"
      titleKey="actions.startTitle"
      explanationKey="actions.startExplain"
    >
      <div [formGroup]="startForm">
        <cp-form-field
          labelKey="actions.startPlan"
          controlId="officer-start-plan"
          [required]="true"
          [errorKey]="startError()"
        >
          <cp-textarea controlId="officer-start-plan" formControlName="note" />
        </cp-form-field>
      </div>
      <cp-button panelActions variant="primary" [busy]="busy() === 'start'" (click)="start()">
        {{ 'actions.startSubmit' | transloco }}
      </cp-button>
    </cp-action-panel>

    <cp-action-panel
      actionId="progress"
      [actions]="actions()"
      titleKey="actions.progressTitle"
      explanationKey="actions.progressExplain"
    >
      <div [formGroup]="progressForm">
        <cp-form-field
          labelKey="actions.progressNote"
          controlId="officer-progress-note"
          [required]="true"
          [errorKey]="progressError()"
        >
          <cp-textarea controlId="officer-progress-note" formControlName="note" />
        </cp-form-field>
      </div>
      <cp-button
        panelActions
        variant="secondary"
        [busy]="busy() === 'progress'"
        (click)="progress()"
      >
        {{ 'actions.progressSubmit' | transloco }}
      </cp-button>
    </cp-action-panel>

    @if (canResolve()) {
      <cp-action-panel
        actionId="resolve"
        [actions]="actions()"
        titleKey="actions.resolveTitle"
        explanationKey="actions.resolveExplain"
      >
        <div [formGroup]="resolveForm">
          <cp-form-field
            labelKey="actions.resolveNote"
            controlId="officer-resolve-note"
            [required]="true"
            [errorKey]="resolveNoteError()"
          >
            <cp-textarea controlId="officer-resolve-note" formControlName="note" />
          </cp-form-field>
        </div>
        <cp-image-uploader (fileChange)="onPhoto($event)" />
        @if (photoError(); as photoErr) {
          <p class="cp-officer-resolve__photo-error" role="alert">{{ photoErr | transloco }}</p>
        }
        <cp-button panelActions variant="primary" [busy]="busy() === 'resolve'" (click)="resolve()">
          {{ 'actions.resolveSubmit' | transloco }}
        </cp-button>
      </cp-action-panel>
    }
  `,
  styles: `
    :host {
      display: flex;
      flex-direction: column;
      gap: var(--cp-space-4);
    }
    .cp-officer-resolve__photo-error {
      margin: 0;
      color: var(--cp-color-error-text);
    }
  `,
})
export class OfficerActionPanelsComponent {
  private readonly api = inject(ApiClient);
  private readonly fb = inject(FormBuilder);
  private readonly router = inject(Router);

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
    return length >= 5 && length <= 1000;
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
