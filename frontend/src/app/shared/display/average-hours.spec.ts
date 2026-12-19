import { formatAverageHours, hasAverageHours, NO_AVERAGE_DISPLAY } from './average-hours';

describe('formatAverageHours (EC-51, OD-7)', () => {
  it('uses the exact em dash for a missing average', () => {
    expect(NO_AVERAGE_DISPLAY).toBe('\u2014');
    expect(formatAverageHours(null)).toBe('—');
    expect(formatAverageHours(undefined)).toBe('—');
    expect(formatAverageHours(Number.NaN)).toBe('—');
    expect(hasAverageHours(null)).toBe(false);
  });

  it('keeps a genuine zero', () => {
    expect(formatAverageHours(0)).toBe('0.0');
    expect(hasAverageHours(0)).toBe(true);
  });

  it('formats non-zero values to one decimal', () => {
    expect(formatAverageHours(10.54)).toBe('10.5');
    expect(formatAverageHours(3)).toBe('3.0');
  });
});
