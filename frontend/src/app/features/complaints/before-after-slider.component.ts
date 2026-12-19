import { ChangeDetectionStrategy, Component, input, signal } from '@angular/core';
import { TranslocoPipe } from '@jsverse/transloco';

/** C-34 before/after evidence comparison (IMP-127). */
@Component({
  selector: 'cp-before-after-slider',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [TranslocoPipe],
  template: `
    <section class="cp-ba" [attr.aria-label]="'detail.beforeAfter' | transloco">
      <div class="cp-ba__frame">
        <img class="cp-ba__img" [src]="afterUrl()" [attr.alt]="'detail.after' | transloco" />
        <img
          class="cp-ba__img cp-ba__img--before"
          [src]="beforeUrl()"
          [attr.alt]="'detail.before' | transloco"
          [style.clip-path]="'inset(0 ' + (100 - position()) + '% 0 0)'"
        />
        <div class="cp-ba__divider" [style.left.%]="position()" aria-hidden="true"></div>
      </div>
      <label class="cp-ba__label" for="cp-ba-range">
        {{ 'detail.beforeAfterControl' | transloco }}
      </label>
      <input
        id="cp-ba-range"
        class="cp-ba__range"
        type="range"
        min="0"
        max="100"
        [value]="position()"
        [attr.aria-valuetext]="'detail.beforeAfterValueText' | transloco: { percent: position() }"
        (input)="onInput($event)"
      />
      <div class="cp-ba__captions">
        <span>{{ 'detail.before' | transloco }}</span>
        <span>{{ 'detail.after' | transloco }}</span>
      </div>
    </section>
  `,
  styles: `
    .cp-ba {
      display: flex;
      flex-direction: column;
      gap: var(--cp-space-3);
    }
    .cp-ba__frame {
      position: relative;
      overflow: hidden;
      border-radius: var(--cp-radius-md);
      border: var(--cp-border-width-1) solid var(--cp-color-border-subtle);
      aspect-ratio: 4 / 3;
      background: var(--cp-color-bg-sunken);
    }
    .cp-ba__img {
      position: absolute;
      inset: 0;
      display: block;
      width: 100%;
      height: 100%;
      object-fit: cover;
    }
    .cp-ba__img--before {
      z-index: 1;
    }
    .cp-ba__divider {
      position: absolute;
      top: 0;
      bottom: 0;
      width: 2px;
      background: var(--cp-color-text-on-primary);
      box-shadow: 0 0 0 1px rgba(0, 0, 0, 0.35);
      transform: translateX(-50%);
      pointer-events: none;
    }
    .cp-ba__label {
      font-size: var(--cp-font-size-label);
      font-weight: var(--cp-font-weight-semibold);
    }
    .cp-ba__range {
      width: 100%;
      min-height: var(--cp-touch-target);
      accent-color: var(--cp-color-primary);
    }
    .cp-ba__range:focus-visible {
      outline: var(--cp-border-width-focus) solid var(--cp-color-focus-ring);
      outline-offset: var(--cp-focus-offset);
    }
    .cp-ba__captions {
      display: flex;
      justify-content: space-between;
      font-size: var(--cp-font-size-caption);
      color: var(--cp-color-text-secondary);
    }
  `,
})
export class BeforeAfterSliderComponent {
  readonly beforeUrl = input.required<string>();
  readonly afterUrl = input.required<string>();

  readonly position = signal(50);

  onInput(event: Event): void {
    const value = Number((event.target as HTMLInputElement).value);
    this.position.set(Number.isFinite(value) ? value : 50);
  }
}
