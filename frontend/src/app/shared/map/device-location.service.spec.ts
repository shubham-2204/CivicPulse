import { TestBed } from '@angular/core/testing';
import { DeviceLocationError, DeviceLocationService } from './device-location.service';

describe('DeviceLocationService (IMP-120)', () => {
  beforeEach(() => {
    TestBed.configureTestingModule({});
  });

  it('maps permission denied to DeviceLocationError', async () => {
    const service = TestBed.inject(DeviceLocationService);
    Object.defineProperty(window, 'isSecureContext', { configurable: true, value: true });
    Object.defineProperty(navigator, 'geolocation', {
      configurable: true,
      value: {
        getCurrentPosition: (
          _success: PositionCallback,
          error: PositionErrorCallback,
        ) => {
          error({
            code: 1,
            PERMISSION_DENIED: 1,
            POSITION_UNAVAILABLE: 2,
            TIMEOUT: 3,
            message: 'denied',
          } as GeolocationPositionError);
        },
      },
    });

    await expect(service.getCurrentPosition()).rejects.toEqual(
      expect.objectContaining({ code: 'permission-denied' }) as DeviceLocationError,
    );
  });

  it('rejects when geolocation is missing', async () => {
    const service = TestBed.inject(DeviceLocationService);
    Object.defineProperty(navigator, 'geolocation', {
      configurable: true,
      value: undefined,
    });
    await expect(service.getCurrentPosition()).rejects.toMatchObject({ code: 'unsupported' });
  });
});
