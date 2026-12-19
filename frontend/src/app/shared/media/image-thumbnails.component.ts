import { A11yModule } from '@angular/cdk/a11y';
import { ChangeDetectionStrategy, Component, input, signal } from '@angular/core';
import { TranslocoPipe } from '@jsverse/transloco';
import { CpIconButtonComponent } from '../actions/cp-icon-button.component';

export interface ImageThumbItem {
  id: string;
  url: string;
  captionKey: string;
}

/** C-33 image thumbnails with larger view (IMP-122). */
@Component({
  selector: 'cp-image-thumbnails',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [A11yModule, TranslocoPipe, CpIconButtonComponent],
  template: `
    <ul class="cp-thumbs" role="list">
      @for (item of items(); track item.id; let i = $index) {
        <li>
          <button
            type="button"
            class="cp-thumbs__btn"
            (click)="open(i, $event)"
            [attr.aria-label]="item.captionKey | transloco"
          >
            <img [src]="item.url" alt="" class="cp-thumbs__img" />
            <span class="cp-thumbs__caption">{{ item.captionKey | transloco }}</span>
          </button>
        </li>
      }
    </ul>

    @if (viewerIndex() !== null) {
      <div
        class="cp-thumbs-viewer"
        role="dialog"
        aria-modal="true"
        [attr.aria-label]="'media.viewerTitle' | transloco"
        cdkTrapFocus
        [cdkTrapFocusAutoCapture]="true"
        (keydown.escape)="close()"
      >
        <div class="cp-thumbs-viewer__scrim" aria-hidden="true" (click)="close()"></div>
        <div class="cp-thumbs-viewer__panel">
          <cp-icon-button
            class="cp-thumbs-viewer__close"
            icon="close"
            labelKey="a11y.close"
            (click)="close()"
          />
          <img
            [src]="activeUrl()"
            [attr.alt]="activeCaptionKey() | transloco"
            class="cp-thumbs-viewer__img"
          />
          @if (items().length > 1) {
            <div class="cp-thumbs-viewer__nav">
              <cp-icon-button icon="chevron-left" labelKey="common.previous" (click)="prev()" />
              <cp-icon-button icon="chevron-right" labelKey="common.next" (click)="next()" />
            </div>
          }
        </div>
      </div>
    }
  `,
  styles: `
    .cp-thumbs {
      display: flex;
      flex-wrap: wrap;
      gap: var(--cp-space-3);
      margin: 0;
      padding: 0;
      list-style: none;
    }
    .cp-thumbs__btn {
      display: flex;
      flex-direction: column;
      gap: var(--cp-space-1);
      padding: 0;
      border: var(--cp-border-width-1) solid var(--cp-color-border-subtle);
      border-radius: var(--cp-radius-md);
      background: var(--cp-color-bg-surface);
      color: inherit;
      font: inherit;
      cursor: pointer;
    }
    .cp-thumbs__btn:focus-visible {
      outline: var(--cp-border-width-focus) solid var(--cp-color-focus-ring);
      outline-offset: var(--cp-focus-offset);
    }
    .cp-thumbs__img {
      width: var(--cp-photo-thumb-size);
      height: var(--cp-photo-thumb-size);
      object-fit: cover;
      display: block;
      border-radius: var(--cp-radius-md) var(--cp-radius-md) 0 0;
    }
    .cp-thumbs__caption {
      padding: var(--cp-space-1) var(--cp-space-2);
      font-size: var(--cp-font-size-caption);
      color: var(--cp-color-text-secondary);
    }
    .cp-thumbs-viewer {
      position: fixed;
      inset: 0;
      z-index: var(--cp-z-dialog);
      display: flex;
      align-items: center;
      justify-content: center;
      padding: var(--cp-space-4);
    }
    .cp-thumbs-viewer__scrim {
      position: absolute;
      inset: 0;
      background: var(--cp-color-bg-overlay);
    }
    .cp-thumbs-viewer__panel {
      position: relative;
      z-index: 1;
      max-width: min(96vw, 48rem);
      max-height: 90vh;
      padding: var(--cp-space-4);
      background: var(--cp-color-bg-raised);
      border-radius: var(--cp-radius-lg);
      box-shadow: var(--cp-shadow-3);
    }
    .cp-thumbs-viewer__img {
      max-width: 100%;
      max-height: 70vh;
      display: block;
      margin: 0 auto;
    }
    .cp-thumbs-viewer__close {
      position: absolute;
      top: var(--cp-space-2);
      inset-inline-end: var(--cp-space-2);
    }
    .cp-thumbs-viewer__nav {
      display: flex;
      justify-content: center;
      gap: var(--cp-space-3);
      margin-top: var(--cp-space-3);
    }
  `,
})
export class ImageThumbnailsComponent {
  private opener: HTMLElement | null = null;

  readonly items = input<ImageThumbItem[]>([]);
  readonly viewerIndex = signal<number | null>(null);

  activeUrl(): string {
    const index = this.viewerIndex();
    if (index === null) {
      return '';
    }
    return this.items()[index]?.url ?? '';
  }

  activeCaptionKey(): string {
    const index = this.viewerIndex();
    if (index === null) {
      return 'media.viewerTitle';
    }
    return this.items()[index]?.captionKey ?? 'media.viewerTitle';
  }

  open(index: number, event?: Event): void {
    this.opener =
      event?.currentTarget instanceof HTMLElement
        ? event.currentTarget
        : document.activeElement instanceof HTMLElement
          ? document.activeElement
          : null;
    this.viewerIndex.set(index);
  }

  close(): void {
    this.viewerIndex.set(null);
    queueMicrotask(() => this.opener?.focus());
  }

  prev(): void {
    const index = this.viewerIndex();
    if (index === null) {
      return;
    }
    const len = this.items().length;
    this.viewerIndex.set((index - 1 + len) % len);
  }

  next(): void {
    const index = this.viewerIndex();
    if (index === null) {
      return;
    }
    const len = this.items().length;
    this.viewerIndex.set((index + 1) % len);
  }
}
