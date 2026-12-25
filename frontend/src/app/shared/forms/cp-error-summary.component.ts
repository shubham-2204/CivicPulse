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
  selector: 'cp-error-summary',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [TranslocoPipe],
  templateUrl: './cp-error-summary.component.html',
  styleUrl: './cp-error-summary.component.css',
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
