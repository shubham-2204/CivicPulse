import type { ZonesView } from '../contracts/locations';

/** Localised zone name from the zones payload; falls back to the code when the gazetteer is empty. */
export function zoneDisplayName(code: string, view: ZonesView | null, language: string): string {
  if (!view) {
    return code;
  }
  if (view.other.code === code) {
    return language === 'hi' ? view.other.nameHi : view.other.nameEn;
  }
  const zone = view.zones.find((item) => item.code === code);
  if (!zone) {
    return code;
  }
  return language === 'hi' ? zone.nameHi : zone.nameEn;
}
