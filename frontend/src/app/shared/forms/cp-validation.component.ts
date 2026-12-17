import {
  AfterViewInit,
  ChangeDetectionStrategy,
  Component,
  ElementRef,
  input,
  viewChild,
} from '@angular/core';
import { TranslocoPipe } from '@jsverse/transloco';

export interface CpErrorSummaryItem {
  id: string;
  messageKey: string;
}

@Component({
  selector: 'cp-field-error',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [TranslocoPipe],
  template: `
    @if (messageKey()) {
      <p class="cp-field-error" role="alert">
        <span aria-hidden="true">!</span>
        {{ messageKey()! | transloco }}
      </p>
    }
  `,
  styles: `
    .cp-field-error {
      margin: var(--cp-space-1) 0 0;
      display: flex;
      gap: var(--cp-space-2);
      color: var(--cp-color-error-text);
      font-size: var(--cp-font-size-caption);
    }
  `,
})
export class CpFieldErrorComponent {
  readonly messageKey = input<string | null>(null);
}

@Component({
  selector: 'cp-error-summary',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [TranslocoPipe],
  template: `
    <div
      #summary
      class="cp-error-summary"
      role="alert"
      tabindex="-1"
      [attr.aria-labelledby]="titleId"
    >
      <h2 class="cp-error-summary__title" [id]="titleId">
        {{ titleKey() | transloco }}
      </h2>
      <ul class="cp-error-summary__list">
        @for (item of items(); track item.id) {
          <li>
            <a
              class="cp-error-summary__link"
              [href]="'#' + item.id"
              (click)="focusField($event, item.id)"
            >
              {{ item.messageKey | transloco }}
            </a>
          </li>
        }
      </ul>
    </div>
  `,
  styles: `
    .cp-error-summary {
      padding: var(--cp-space-4);
      border: var(--cp-border-width-1) solid var(--cp-color-error-border);
      border-radius: var(--cp-radius-md);
      background: var(--cp-color-error-bg);
      color: var(--cp-color-error-text);
    }
    .cp-error-summary:focus {
      outline: var(--cp-border-width-focus) solid var(--cp-color-focus-ring);
      outline-offset: var(--cp-focus-offset);
    }
    .cp-error-summary__title {
      margin: 0 0 var(--cp-space-2);
      font-size: var(--cp-font-size-h4);
    }
    .cp-error-summary__list {
      margin: 0;
      padding-inline-start: var(--cp-space-5);
    }
    .cp-error-summary__link {
      color: inherit;
    }
  `,
})
export class CpErrorSummaryComponent implements AfterViewInit {
  readonly titleKey = input('errors.VALIDATION_FAILED');
  readonly items = input<CpErrorSummaryItem[]>([]);
  readonly focusOnInit = input(true);

  readonly titleId = 'cp-error-summary-title';
  private readonly summary = viewChild<ElementRef<HTMLElement>>('summary');

  ngAfterViewInit(): void {
    if (this.focusOnInit()) {
      this.summary()?.nativeElement.focus();
    }
  }

  focusField(event: Event, id: string): void {
    event.preventDefault();
    const el = document.getElementById(id);
    el?.focus();
  }
}
