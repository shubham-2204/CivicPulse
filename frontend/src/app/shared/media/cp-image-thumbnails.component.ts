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
  templateUrl: './cp-image-thumbnails.component.html',
  styleUrl: './cp-image-thumbnails.component.css',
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
