import {
  ChangeDetectionStrategy,
  Component,
  ElementRef,
  effect,
  input,
  output,
  viewChild,
} from '@angular/core';
import { A11yModule } from '@angular/cdk/a11y';
import { TranslocoPipe } from '@jsverse/transloco';
import { CpButtonComponent } from '../actions/cp-button.component';

let nextDialogId = 0;

@Component({
  selector: 'cp-dialog',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [A11yModule, CpButtonComponent, TranslocoPipe],
  template: `
    @if (open()) {
      <div class="cp-dialog-root">
        <div class="cp-dialog__scrim" aria-hidden="true"></div>
        <div
          #dialog
          class="cp-dialog"
          cdkTrapFocus
          cdkTrapFocusAutoCapture
          tabindex="-1"
          [attr.role]="destructive() ? 'alertdialog' : 'dialog'"
          aria-modal="true"
          [attr.aria-labelledby]="titleId"
          [attr.aria-describedby]="bodyId"
          (keydown.escape)="cancel()"
        >
          <h2 class="cp-dialog__title" [id]="titleId" tabindex="-1">
            {{ titleKey() | transloco }}
          </h2>
          <p class="cp-dialog__body" [id]="bodyId">{{ bodyKey() | transloco }}</p>
          <div class="cp-dialog__actions">
            <cp-button variant="secondary" (click)="cancel()">
              {{ cancelLabelKey() | transloco }}
            </cp-button>
            <cp-button
              [variant]="destructive() ? 'danger' : 'primary'"
              [busy]="confirmBusy()"
              (click)="confirm()"
            >
              {{ confirmLabelKey() | transloco }}
            </cp-button>
          </div>
        </div>
      </div>
    }
  `,
  styles: `
    .cp-dialog-root {
      position: fixed;
      inset: 0;
      z-index: var(--cp-z-dialog);
      display: flex;
      align-items: center;
      justify-content: center;
      padding: var(--cp-space-4);
    }
    .cp-dialog__scrim {
      position: absolute;
      inset: 0;
      background: var(--cp-color-bg-overlay);
      z-index: var(--cp-z-scrim);
    }
    .cp-dialog {
      position: relative;
      z-index: calc(var(--cp-z-scrim) + 1);
      width: min(100%, var(--cp-dialog-max-width));
      padding: var(--cp-space-6);
      border-radius: var(--cp-radius-lg);
      background: var(--cp-color-bg-raised);
      box-shadow: var(--cp-shadow-3, 0 8px 24px rgba(0, 0, 0, 0.18));
    }
    .cp-dialog__title {
      margin: 0 0 var(--cp-space-3);
      font-size: var(--cp-font-size-h2);
    }
    .cp-dialog__title:focus {
      outline: none;
    }
    .cp-dialog__body {
      margin: 0 0 var(--cp-space-6);
      color: var(--cp-color-text-secondary);
    }
    .cp-dialog__actions {
      display: flex;
      flex-wrap: wrap;
      justify-content: flex-end;
      gap: var(--cp-space-3);
    }
    @media (max-width: 39.99rem) {
      .cp-dialog-root {
        align-items: flex-end;
        padding: 0;
      }
      .cp-dialog {
        width: 100%;
        border-radius: var(--cp-radius-lg) var(--cp-radius-lg) 0 0;
      }
      .cp-dialog__actions {
        flex-direction: column-reverse;
      }
      .cp-dialog__actions > * {
        width: 100%;
      }
    }
  `,
})
export class CpDialogComponent {
  private opener: HTMLElement | null = null;
  private readonly instanceId = ++nextDialogId;

  readonly open = input(false);
  readonly titleKey = input.required<string>();
  readonly bodyKey = input.required<string>();
  readonly confirmLabelKey = input('dialogs.confirm');
  readonly cancelLabelKey = input('dialogs.cancel');
  readonly destructive = input(true);
  readonly confirmBusy = input(false);

  readonly confirmed = output<void>();
  readonly cancelled = output<void>();
  readonly openChange = output<boolean>();

  readonly titleId = `cp-dialog-title-${this.instanceId}`;
  readonly bodyId = `cp-dialog-body-${this.instanceId}`;
  private readonly dialog = viewChild<ElementRef<HTMLElement>>('dialog');

  constructor() {
    effect(() => {
      if (this.open()) {
        this.opener =
          document.activeElement instanceof HTMLElement ? document.activeElement : this.opener;
        queueMicrotask(() => {
          if (this.destructive()) {
            this.dialog()?.nativeElement.querySelector<HTMLElement>('h2')?.focus();
          }
        });
      }
    });
  }

  confirm(): void {
    this.confirmed.emit();
    this.close();
  }

  cancel(): void {
    this.cancelled.emit();
    this.close();
  }

  private close(): void {
    this.openChange.emit(false);
    queueMicrotask(() => this.opener?.focus());
  }
}
