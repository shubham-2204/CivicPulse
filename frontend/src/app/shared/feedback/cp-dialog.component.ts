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
  templateUrl: './cp-dialog.component.html',
  styleUrl: './cp-dialog.component.css',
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
