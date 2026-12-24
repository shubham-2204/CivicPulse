import {
  ChangeDetectionStrategy,
  Component,
  ElementRef,
  OnDestroy,
  OnInit,
  inject,
  input,
  output,
  signal,
  viewChild,
} from '@angular/core';
import { TranslocoPipe } from '@jsverse/transloco';
import { SessionService } from '../../core/session/session.service';
import { CpButtonComponent } from '../actions/cp-button.component';
import { CameraCaptureService, CameraError } from './camera-capture.service';
import { ImageThumbnailsComponent } from './cp-image-thumbnails.component';

/** C-31 image uploader with C-32 camera path (IMP-122). */
@Component({
  selector: 'cp-image-uploader',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [TranslocoPipe, CpButtonComponent, ImageThumbnailsComponent],
  template: `
    <div class="cp-uploader" [class.cp-uploader--error]="!!errorKey()">
      @if (!file() && !cameraOpen()) {
        <div class="cp-uploader__empty">
          <p class="cp-uploader__hint">{{ 'media.uploaderHint' | transloco }}</p>
          <div class="cp-uploader__actions">
            <cp-button variant="secondary" type="button" (click)="pickFile()">
              {{ 'media.chooseFile' | transloco }}
            </cp-button>
            <cp-button variant="tertiary" type="button" (click)="startCamera()">
              {{ 'media.useCamera' | transloco }}
            </cp-button>
          </div>
        </div>
      }

      @if (cameraOpen()) {
        <div class="cp-uploader__camera">
          @if (cameraErrorKey(); as camErr) {
            <p class="cp-uploader__error" role="alert">{{ camErr | transloco }}</p>
            <cp-button variant="secondary" type="button" (click)="cancelCamera()">
              {{ 'media.backToFile' | transloco }}
            </cp-button>
          } @else if (pendingBlob()) {
            <img [src]="previewUrl()" alt="" class="cp-uploader__preview" />
            <div class="cp-uploader__actions">
              <cp-button variant="primary" type="button" (click)="acceptCapture()">
                {{ 'media.usePhoto' | transloco }}
              </cp-button>
              <cp-button variant="secondary" type="button" (click)="retake()">
                {{ 'media.retake' | transloco }}
              </cp-button>
            </div>
          } @else {
            <video
              #video
              autoplay
              playsinline
              muted
              aria-hidden="true"
              class="cp-uploader__video"
            ></video>
            <div class="cp-uploader__actions">
              <cp-button variant="primary" type="button" [busy]="capturing()" (click)="capture()">
                {{ 'media.capture' | transloco }}
              </cp-button>
              <cp-button variant="secondary" type="button" (click)="cancelCamera()">
                {{ 'dialogs.cancel' | transloco }}
              </cp-button>
            </div>
          }
        </div>
      }

      @if (file() && !cameraOpen()) {
        <cp-image-thumbnails
          [items]="[{ id: 'chosen', url: previewUrl(), captionKey: 'media.original' }]"
        />
        <p class="cp-uploader__name">{{ file()!.name }}</p>
        <div class="cp-uploader__actions">
          <cp-button variant="secondary" type="button" (click)="pickFile()">
            {{ 'media.replace' | transloco }}
          </cp-button>
          <cp-button variant="tertiary" type="button" (click)="clear()">
            {{ 'media.remove' | transloco }}
          </cp-button>
        </div>
      }

      @if (errorKey(); as err) {
        <p class="cp-uploader__error" role="alert">{{ err | transloco }}</p>
      }

      <input
        #fileInput
        type="file"
        accept="image/png,image/jpeg,.png,.jpg,.jpeg"
        class="cp-uploader__input"
        (change)="onFileSelected($event)"
      />
    </div>
  `,
  styles: `
    .cp-uploader {
      display: flex;
      flex-direction: column;
      gap: var(--cp-space-3);
      padding: var(--cp-space-4);
      border: var(--cp-border-width-2) dashed var(--cp-color-border-control);
      border-radius: var(--cp-radius-md);
      background: var(--cp-color-bg-sunken);
    }
    .cp-uploader--error {
      border-color: var(--cp-color-error-fg);
    }
    .cp-uploader__actions {
      display: flex;
      flex-wrap: wrap;
      gap: var(--cp-space-3);
    }
    .cp-uploader__hint,
    .cp-uploader__name {
      margin: 0;
      color: var(--cp-color-text-secondary);
      font-size: var(--cp-font-size-caption);
    }
    .cp-uploader__error {
      margin: 0;
      color: var(--cp-color-error-text);
    }
    .cp-uploader__input {
      position: absolute;
      width: 1px;
      height: 1px;
      overflow: hidden;
      clip: rect(0 0 0 0);
    }
    .cp-uploader__video,
    .cp-uploader__preview {
      width: 100%;
      max-height: 60vh;
      object-fit: contain;
      background: #000;
      border-radius: var(--cp-radius-md);
    }
  `,
})
export class ImageUploaderComponent implements OnInit, OnDestroy {
  private readonly session = inject(SessionService);
  private readonly camera = inject(CameraCaptureService);
  private readonly fileInput = viewChild<ElementRef<HTMLInputElement>>('fileInput');
  private readonly videoRef = viewChild<ElementRef<HTMLVideoElement>>('video');

  readonly disabled = input(false);
  /** Already-accepted photo to show again when a wizard step is re-entered; not re-emitted. */
  readonly initialFile = input<File | null>(null);
  readonly fileChange = output<File | null>();

  readonly file = signal<File | null>(null);
  readonly errorKey = signal<string | null>(null);
  readonly cameraOpen = signal(false);
  readonly cameraErrorKey = signal<string | null>(null);
  readonly capturing = signal(false);
  readonly pendingBlob = signal<Blob | null>(null);
  readonly previewUrl = signal('');

  private stream: MediaStream | null = null;
  private objectUrl: string | null = null;

  ngOnInit(): void {
    const initial = this.initialFile();
    if (initial) {
      this.file.set(initial);
      this.setPreview(URL.createObjectURL(initial));
    }
  }

  ngOnDestroy(): void {
    this.teardownCamera();
    this.revokePreview();
  }

  /** BR-RPT-12: clear photo after a failed submit while keeping other fields. */
  resetPhoto(): void {
    this.clear();
  }

  pickFile(): void {
    if (this.disabled()) {
      return;
    }
    this.fileInput()?.nativeElement.click();
  }

  onFileSelected(event: Event): void {
    const input = event.target as HTMLInputElement;
    const chosen = input.files?.[0] ?? null;
    input.value = '';
    if (!chosen) {
      return;
    }
    void this.applyFile(chosen);
  }

  clear(): void {
    this.file.set(null);
    this.errorKey.set(null);
    this.revokePreview();
    this.fileChange.emit(null);
  }

  async startCamera(): Promise<void> {
    if (this.disabled()) {
      return;
    }
    this.cameraOpen.set(true);
    this.cameraErrorKey.set(null);
    this.pendingBlob.set(null);
    try {
      this.stream = await this.camera.openStream();
      await new Promise<void>((resolve) => setTimeout(resolve, 0));
      const video = this.videoRef()?.nativeElement;
      if (video && this.stream) {
        video.srcObject = this.stream;
        await video.play();
      }
    } catch (error) {
      if (error instanceof CameraError && error.code === 'permission-denied') {
        this.cameraErrorKey.set('media.cameraDenied');
      } else {
        this.cameraErrorKey.set('media.cameraUnavailable');
      }
      this.teardownCamera();
    }
  }

  async capture(): Promise<void> {
    const video = this.videoRef()?.nativeElement;
    if (!video || this.capturing()) {
      return;
    }
    this.capturing.set(true);
    try {
      const blob = await this.camera.captureFrame(video);
      this.pendingBlob.set(blob);
      this.setPreview(URL.createObjectURL(blob));
      this.teardownCamera();
    } catch {
      this.cameraErrorKey.set('media.cameraUnavailable');
    } finally {
      this.capturing.set(false);
    }
  }

  acceptCapture(): void {
    const blob = this.pendingBlob();
    if (!blob) {
      return;
    }
    const file = new File([blob], `capture-${Date.now()}.jpg`, { type: 'image/jpeg' });
    this.cameraOpen.set(false);
    this.pendingBlob.set(null);
    void this.applyFile(file);
  }

  retake(): void {
    this.pendingBlob.set(null);
    this.revokePreview();
    void this.startCamera();
  }

  cancelCamera(): void {
    this.cameraOpen.set(false);
    this.pendingBlob.set(null);
    this.cameraErrorKey.set(null);
    this.teardownCamera();
    if (!this.file()) {
      this.revokePreview();
    }
  }

  private async applyFile(file: File): Promise<void> {
    const limits = this.session.limits();
    const maxBytes = limits?.photoMaxBytes ?? 5_242_880;
    if (file.size > maxBytes) {
      this.errorKey.set('media.fileTooLarge');
      return;
    }
    if (!/^image\/(png|jpeg)$/i.test(file.type) && !/\.(png|jpe?g)$/i.test(file.name)) {
      this.errorKey.set('media.fileType');
      return;
    }
    const size = await readImageSize(file);
    if (
      size &&
      (size.width > 5000 || size.height > 5000 || size.width * size.height > 12_000_000)
    ) {
      this.errorKey.set('media.fileDimensions');
      return;
    }
    this.errorKey.set(null);
    this.file.set(file);
    this.setPreview(URL.createObjectURL(file));
    this.fileChange.emit(file);
  }

  private setPreview(url: string): void {
    this.revokePreview();
    this.objectUrl = url;
    this.previewUrl.set(url);
  }

  private revokePreview(): void {
    if (this.objectUrl) {
      URL.revokeObjectURL(this.objectUrl);
      this.objectUrl = null;
    }
    this.previewUrl.set('');
  }

  private teardownCamera(): void {
    this.camera.stopStream(this.stream);
    this.stream = null;
    const video = this.videoRef()?.nativeElement;
    if (video) {
      video.srcObject = null;
    }
  }
}

function readImageSize(file: File): Promise<{ width: number; height: number } | null> {
  return new Promise((resolve) => {
    const url = URL.createObjectURL(file);
    const image = new Image();
    image.onload = () => {
      URL.revokeObjectURL(url);
      resolve({ width: image.naturalWidth, height: image.naturalHeight });
    };
    image.onerror = () => {
      URL.revokeObjectURL(url);
      resolve(null);
    };
    image.src = url;
  });
}
