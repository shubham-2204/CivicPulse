import { Injectable } from '@angular/core';

export interface DevicePosition {
  lat: number;
  lon: number;
  accuracyMeters: number | null;
}

export type DeviceLocationErrorCode =
  | 'unsupported'
  | 'insecure'
  | 'permission-denied'
  | 'unavailable'
  | 'timeout';

export class DeviceLocationError extends Error {
  constructor(readonly code: DeviceLocationErrorCode) {
    super(code);
    this.name = 'DeviceLocationError';
  }
}

/**
 * Browser geolocation wrapper (TRD §16.4).
 * Timeout 10 s, enableHighAccuracy false, maximumAge 60 s.
 */
@Injectable({ providedIn: 'root' })
export class DeviceLocationService {
  getCurrentPosition(): Promise<DevicePosition> {
    if (typeof navigator === 'undefined' || !navigator.geolocation) {
      return Promise.reject(new DeviceLocationError('unsupported'));
    }
    if (typeof window !== 'undefined' && !window.isSecureContext) {
      return Promise.reject(new DeviceLocationError('insecure'));
    }

    return new Promise((resolve, reject) => {
      navigator.geolocation.getCurrentPosition(
        (position) => {
          resolve({
            lat: position.coords.latitude,
            lon: position.coords.longitude,
            accuracyMeters: Number.isFinite(position.coords.accuracy)
              ? position.coords.accuracy
              : null,
          });
        },
        (error) => {
          switch (error.code) {
            case error.PERMISSION_DENIED:
              reject(new DeviceLocationError('permission-denied'));
              break;
            case error.POSITION_UNAVAILABLE:
              reject(new DeviceLocationError('unavailable'));
              break;
            case error.TIMEOUT:
              reject(new DeviceLocationError('timeout'));
              break;
            default:
              reject(new DeviceLocationError('unavailable'));
          }
        },
        {
          enableHighAccuracy: false,
          timeout: 10_000,
          maximumAge: 60_000,
        },
      );
    });
  }
}
