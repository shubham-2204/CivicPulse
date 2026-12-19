/** EC-51 / OD-7: shown when there is no average (no verified closure yet). */
export const NO_AVERAGE_DISPLAY = '—';

/** Average hours to verified closure, one decimal; a genuine 0 stays "0.0". */
export function formatAverageHours(value: number | null | undefined): string {
  if (value === null || value === undefined || !Number.isFinite(value)) {
    return NO_AVERAGE_DISPLAY;
  }
  return value.toFixed(1);
}

export function hasAverageHours(value: number | null | undefined): boolean {
  return formatAverageHours(value) !== NO_AVERAGE_DISPLAY;
}
