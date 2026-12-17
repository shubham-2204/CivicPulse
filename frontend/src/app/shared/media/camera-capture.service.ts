import { Injectable } from '@angular/core';

export type CameraErrorCode = 'unsupported' | 'insecure' | 'permission-denied' | 'unavailable';

export class CameraError extends Error {
  constructor(readonly code: CameraErrorCode) {
    super(code);
    this.name = 'CameraError';
  }
}

const MAX_SIDE_PX = 2400;
const JPEG_QUALITY = 0.92;

/** C-32 camera capture helpers (TRD §15.6, TD-37). */
@Injectable({ providedIn: 'root' })
export class CameraCaptureService {
  async openStream(): Promise<MediaStream> {
    if (typeof navigator === 'undefined' || !navigator.mediaDevices?.getUserMedia) {
      throw new CameraError('unsupported');
    }
    if (typeof window !== 'undefined' && !window.isSecureContext) {
      throw new CameraError('insecure');
    }
    try {
      return await navigator.mediaDevices.getUserMedia({
        video: { facingMode: { ideal: 'environment' } },
        audio: false,
      });
    } catch (error) {
      const name = error instanceof DOMException ? error.name : '';
      if (name === 'NotAllowedError' || name === 'PermissionDeniedError') {
        throw new CameraError('permission-denied');
      }
      throw new CameraError('unavailable');
    }
  }

  stopStream(stream: MediaStream | null): void {
    stream?.getTracks().forEach((track) => track.stop());
  }

  /** Capture a video frame, downscale longest side to 2,400 px, export JPEG. */
  async captureFrame(video: HTMLVideoElement): Promise<Blob> {
    const width = video.videoWidth || 1;
    const height = video.videoHeight || 1;
    const scale = Math.min(1, MAX_SIDE_PX / Math.max(width, height));
    const targetW = Math.max(1, Math.round(width * scale));
    const targetH = Math.max(1, Math.round(height * scale));

    const canvas = document.createElement('canvas');
    canvas.width = targetW;
    canvas.height = targetH;
    const ctx = canvas.getContext('2d');
    if (!ctx) {
      throw new CameraError('unavailable');
    }
    ctx.drawImage(video, 0, 0, targetW, targetH);

    const blob = await new Promise<Blob | null>((resolve) =>
      canvas.toBlob((result) => resolve(result), 'image/jpeg', JPEG_QUALITY),
    );
    if (!blob) {
      throw new CameraError('unavailable');
    }
    return blob;
  }
}
