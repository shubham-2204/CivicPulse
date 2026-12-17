import { TestBed } from '@angular/core/testing';
import { CameraCaptureService, CameraError } from './camera-capture.service';

describe('CameraCaptureService (IMP-122)', () => {
  beforeEach(() => {
    TestBed.configureTestingModule({});
  });

  it('rejects when getUserMedia is missing', async () => {
    const service = TestBed.inject(CameraCaptureService);
    Object.defineProperty(navigator, 'mediaDevices', {
      configurable: true,
      value: undefined,
    });
    await expect(service.openStream()).rejects.toMatchObject({ code: 'unsupported' });
  });

  it('maps permission denial', async () => {
    const service = TestBed.inject(CameraCaptureService);
    Object.defineProperty(window, 'isSecureContext', { configurable: true, value: true });
    Object.defineProperty(navigator, 'mediaDevices', {
      configurable: true,
      value: {
        getUserMedia: async () => {
          throw new DOMException('denied', 'NotAllowedError');
        },
      },
    });
    await expect(service.openStream()).rejects.toEqual(
      expect.objectContaining({ code: 'permission-denied' }) as CameraError,
    );
  });
});
