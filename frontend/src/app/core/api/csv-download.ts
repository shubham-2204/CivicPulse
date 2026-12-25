/** Triggers a browser download of the CivicPulse CSV export. */
export function downloadComplaintsCsv(blob: Blob): void {
  const url = URL.createObjectURL(blob);
  const link = document.createElement('a');
  link.href = url;
  link.download = 'civicpulse-reports.csv';
  link.click();
  URL.revokeObjectURL(url);
}
