import { Injectable, inject } from '@angular/core';
import { PreferenceService } from '../preferences/preference.service';

/** Display-only UTC → local formatting (NFR-LOC-03). Never used for calculations. */
@Injectable({ providedIn: 'root' })
export class TimeFormat {
  private readonly preferences = inject(PreferenceService);

  formatDateTime(isoUtc: string | Date): string {
    const date = typeof isoUtc === 'string' ? new Date(isoUtc) : isoUtc;
    const lang = this.preferences.language();
    const locale = lang === 'hi' ? 'hi-IN-u-nu-latn' : 'en-IN';
    return new Intl.DateTimeFormat(locale, {
      dateStyle: 'medium',
      timeStyle: 'short',
      timeZone: Intl.DateTimeFormat().resolvedOptions().timeZone,
    }).format(date);
  }
}
