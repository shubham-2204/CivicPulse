import {
  ChangeDetectionStrategy,
  Component,
  computed,
  DOCUMENT,
  inject,
  input,
  output,
} from '@angular/core';
import { RouterLink } from '@angular/router';
import { TranslocoPipe, TranslocoService } from '@jsverse/transloco';
import { CpIconComponent } from '../icons/cp-icon.component';
import type { CpIconName } from '../icons/icon-registry';
import type { ComplaintStatus } from '../labels/cp-status-chip.component';

@Component({
  selector: 'cp-kpi-tile',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [RouterLink, TranslocoPipe, CpIconComponent],
  template: `
    @switch (variant()) {
      @case ('linked') {
        @if (routerLink(); as link) {
          <a
            class="cp-kpi"
            [attr.data-status]="statusBorder()"
            [routerLink]="link"
            [queryParams]="queryParams()"
            [fragment]="fragment() ?? undefined"
            [attr.aria-label]="accessibleName()"
            (click)="focusFragmentTarget()"
          >
            <span class="cp-kpi__stripe" aria-hidden="true"></span>
            @if (icon(); as iconName) {
              <cp-icon [name]="iconName" size="lg" />
            }
            <span class="cp-kpi__value">{{ value() }}</span>
            <span class="cp-kpi__label">{{ labelKey() | transloco }}</span>
            @if (unitKey()) {
              <span class="cp-kpi__unit">{{ unitKey()! | transloco }}</span>
            }
            <cp-icon class="cp-kpi__chevron" name="chevron-right" size="sm" />
          </a>
        } @else {
          <a
            class="cp-kpi"
            [attr.data-status]="statusBorder()"
            [attr.href]="href()"
            [attr.aria-label]="accessibleName()"
          >
            <span class="cp-kpi__stripe" aria-hidden="true"></span>
            @if (icon(); as iconName) {
              <cp-icon [name]="iconName" size="lg" />
            }
            <span class="cp-kpi__value">{{ value() }}</span>
            <span class="cp-kpi__label">{{ labelKey() | transloco }}</span>
            @if (unitKey()) {
              <span class="cp-kpi__unit">{{ unitKey()! | transloco }}</span>
            }
            <cp-icon class="cp-kpi__chevron" name="chevron-right" size="sm" />
          </a>
        }
      }
      @case ('filter') {
        <button
          type="button"
          class="cp-kpi cp-kpi--filter"
          [class.cp-kpi--pressed]="pressed()"
          [attr.data-status]="statusBorder()"
          [attr.aria-pressed]="pressed()"
          [attr.aria-label]="accessibleName()"
          (click)="pressedChange.emit(!pressed())"
        >
          <span class="cp-kpi__stripe" aria-hidden="true"></span>
          @if (icon(); as iconName) {
            <cp-icon [name]="iconName" size="lg" />
          }
          <span class="cp-kpi__value">{{ value() }}</span>
          <span class="cp-kpi__label">{{ labelKey() | transloco }}</span>
          @if (unitKey()) {
            <span class="cp-kpi__unit">{{ unitKey()! | transloco }}</span>
          }
        </button>
      }
      @default {
        <div
          class="cp-kpi"
          role="group"
          [attr.data-status]="statusBorder()"
          [attr.aria-labelledby]="labelId"
        >
          <span class="cp-kpi__stripe" aria-hidden="true"></span>
          @if (icon(); as iconName) {
            <cp-icon [name]="iconName" size="lg" />
          }
          <span class="cp-kpi__value">{{ value() }}</span>
          <span class="cp-kpi__label" [id]="labelId">{{ labelKey() | transloco }}</span>
          @if (unitKey()) {
            <span class="cp-kpi__unit">{{ unitKey()! | transloco }}</span>
          }
        </div>
      }
    }
  `,
  styles: `
    :host {
      display: block;
    }
    .cp-kpi {
      position: relative;
      display: flex;
      flex-direction: column;
      gap: var(--cp-space-1);
      min-height: 6rem;
      min-width: 0;
      padding: var(--cp-space-4);
      border: var(--cp-border-width-1) solid var(--cp-color-border-subtle);
      border-radius: var(--cp-radius-md);
      background: var(--cp-color-bg-surface);
      color: inherit;
      text-decoration: none;
      text-align: start;
      font: inherit;
      width: 100%;
      cursor: default;
      overflow-wrap: anywhere;
    }
    .cp-kpi--filter {
      cursor: pointer;
    }
    .cp-kpi--pressed {
      border-width: var(--cp-border-width-2);
      border-color: var(--cp-color-primary);
      background: var(--cp-color-primary-subtle);
    }
    a.cp-kpi:hover {
      box-shadow: var(--cp-shadow-1, 0 1px 2px rgba(0, 0, 0, 0.08));
    }
    a.cp-kpi:focus-visible,
    button.cp-kpi:focus-visible {
      outline: var(--cp-border-width-focus) solid var(--cp-color-focus-ring);
      outline-offset: var(--cp-focus-offset);
    }
    .cp-kpi__stripe {
      position: absolute;
      inset-inline: 0;
      top: 0;
      height: 4px;
      border-radius: var(--cp-radius-md) var(--cp-radius-md) 0 0;
      background: var(--cp-color-border-control);
    }
    .cp-kpi[data-status='REPORTED'] .cp-kpi__stripe {
      background: var(--cp-color-status-reported-border);
    }
    .cp-kpi[data-status='ASSIGNED'] .cp-kpi__stripe {
      background: var(--cp-color-status-assigned-border);
    }
    .cp-kpi[data-status='IN_PROGRESS'] .cp-kpi__stripe {
      background: var(--cp-color-status-in-progress-border);
    }
    .cp-kpi[data-status='RESOLVED'] .cp-kpi__stripe {
      background: var(--cp-color-status-resolved-border);
    }
    .cp-kpi[data-status='CLOSED'] .cp-kpi__stripe {
      background: var(--cp-color-status-closed-border);
    }
    .cp-kpi[data-status='REJECTED'] .cp-kpi__stripe {
      background: var(--cp-color-status-rejected-border);
    }
    .cp-kpi__value {
      font-size: var(--cp-font-size-kpi);
      font-weight: var(--cp-font-weight-bold);
      line-height: var(--cp-line-height-kpi);
    }
    .cp-kpi__label {
      font-size: var(--cp-font-size-label);
      line-height: var(--cp-line-height-label);
      font-weight: var(--cp-font-weight-semibold);
    }
    .cp-kpi__unit {
      font-size: var(--cp-font-size-caption);
      color: var(--cp-color-text-muted);
    }
    .cp-kpi__chevron {
      position: absolute;
      inset-inline-end: var(--cp-space-3);
      top: 50%;
      transform: translateY(-50%);
    }
  `,
})
export class CpKpiTileComponent {
  private readonly transloco = inject(TranslocoService);
  private readonly document = inject(DOCUMENT);

  readonly variant = input<'static' | 'linked' | 'filter'>('static');
  readonly value = input.required<string | number>();
  readonly labelKey = input.required<string>();
  readonly unitKey = input<string | null>(null);
  readonly icon = input<CpIconName | null>(null);
  readonly statusBorder = input<ComplaintStatus | null>(null);
  readonly href = input<string | null>(null);
  readonly routerLink = input<string | unknown[] | null>(null);
  readonly queryParams = input<Record<string, string> | null>(null);
  /** In-page target id; the element should carry tabindex="-1" so it can take focus. */
  readonly fragment = input<string | null>(null);
  readonly pressed = input(false);
  readonly pressedChange = output<boolean>();

  readonly labelId = `cp-kpi-${Math.random().toString(36).slice(2, 9)}`;

  readonly accessibleName = computed(
    () => `${this.transloco.translate(this.labelKey())}, ${this.value()}`,
  );

  /** Router anchor scrolling skips a repeated same-URL fragment, so focus the target directly. */
  focusFragmentTarget(): void {
    const id = this.fragment();
    if (!id) {
      return;
    }
    setTimeout(() => {
      const target = this.document.getElementById(id);
      if (!target) {
        return;
      }
      target.scrollIntoView?.({ block: 'start' });
      target.focus({ preventScroll: true });
    });
  }
}
