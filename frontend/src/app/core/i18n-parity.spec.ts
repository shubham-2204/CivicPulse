import en from '../../assets/i18n/en.json';
import hi from '../../assets/i18n/hi.json';
import {
  CATALOGUE_ERROR_CODES,
  CATEGORY_CODES,
  DEPARTMENT_CODES,
} from './i18n-catalogue-codes';

function flatten(obj: unknown, prefix = ''): Record<string, string> {
  if (obj === null || typeof obj !== 'object') {
    return { [prefix]: String(obj) };
  }
  const out: Record<string, string> = {};
  for (const [key, value] of Object.entries(obj as Record<string, unknown>)) {
    const next = prefix ? `${prefix}.${key}` : key;
    if (value !== null && typeof value === 'object') {
      Object.assign(out, flatten(value, next));
    } else {
      out[next] = String(value ?? '');
    }
  }
  return out;
}

describe('i18n parity (IMP-087)', () => {
  const enFlat = flatten(en);
  const hiFlat = flatten(hi);

  it('has matching key sets for en and hi', () => {
    expect(Object.keys(hiFlat).sort()).toEqual(Object.keys(enFlat).sort());
  });

  it('has no empty values', () => {
    for (const [key, value] of Object.entries(enFlat)) {
      expect(value.trim(), `en ${key}`).not.toBe('');
    }
    for (const [key, value] of Object.entries(hiFlat)) {
      expect(value.trim(), `hi ${key}`).not.toBe('');
    }
  });

  it('covers every catalogue error code', () => {
    for (const code of CATALOGUE_ERROR_CODES) {
      expect(enFlat[`errors.${code}`], `en errors.${code}`).toBeTruthy();
      expect(hiFlat[`errors.${code}`], `hi errors.${code}`).toBeTruthy();
    }
  });

  it('covers department and category catalogue keys', () => {
    for (const code of DEPARTMENT_CODES) {
      expect(enFlat[`catalogue.departments.${code}`]).toBeTruthy();
      expect(hiFlat[`catalogue.departments.${code}`]).toBeTruthy();
    }
    for (const code of CATEGORY_CODES) {
      expect(enFlat[`catalogue.categories.${code}`]).toBeTruthy();
      expect(hiFlat[`catalogue.categories.${code}`]).toBeTruthy();
    }
  });
});
