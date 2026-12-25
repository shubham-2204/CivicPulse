import { existsSync, readFileSync } from 'node:fs';
import { dirname, join } from 'node:path';
import { fileURLToPath } from 'node:url';
import en from '../../assets/i18n/en.json';
import hi from '../../assets/i18n/hi.json';

const here = dirname(fileURLToPath(import.meta.url));

function source(relative: string): string {
  const ts = readFileSync(join(here, relative), 'utf8');
  const htmlPath = join(here, relative.replace(/\.ts$/, '.html'));
  if (!existsSync(htmlPath)) {
    return ts;
  }
  return `${ts}\n${readFileSync(htmlPath, 'utf8')}`;
}

describe('SLA, overdue and priority display checklist (IMP-163)', () => {
  it('keeps due, overdue and priority labels in both languages', () => {
    expect(en.status.OVERDUE).toBeTruthy();
    expect(hi.status.OVERDUE).toBeTruthy();
    expect(en.priority.HIGH).toBeTruthy();
    expect(hi.priority.HIGH).toBeTruthy();
    expect(en.detail.dueAt).toBeTruthy();
    expect(hi.detail.dueAt).toBeTruthy();
    expect(en.track.due).toBeTruthy();
    expect(hi.track.due).toBeTruthy();
    expect(en.reports.due).toBeTruthy();
    expect(hi.reports.due).toBeTruthy();
    expect(en.report.targetHours).toBeTruthy();
    expect(hi.report.targetHours).toBeTruthy();
  });

  it('shows due date and overdue badge on the screens the PRD lists', () => {
    const track = source('public/track-page.component.ts');
    const report = source('reporting/report-page.component.ts');
    const categoryTiles = source('reporting/category-tiles.component.ts');
    const acknowledgement = source('complaints/submission-acknowledgement.component.ts');
    const detail = source('complaints/complaint-detail-page.component.ts');
    const myReports = source('complaints/my-reports-page.component.ts');
    const adminDashboard = source('admin/admin-dashboard-page.component.ts');
    const adminReports = source('admin/admin-reports-page.component.ts');
    const officerDashboard = source('officer/officer-dashboard-page.component.ts');
    const officerWork = source('officer/officer-work-page.component.ts');

    expect(track).toContain('cp-overdue-badge');
    expect(track).toContain('item.dueAt');
    expect(categoryTiles).toContain('report.targetHours');
    expect(report).toContain('dueAt: result.dueAt');
    expect(acknowledgement).toContain('ack.dueAt');
    expect(detail).toContain('cp-overdue-badge');
    expect(detail).toContain('detail.dueAt');
    expect(myReports).toContain('cp-overdue-badge');
    expect(myReports).toContain('item.dueAt');
    expect(adminDashboard).toContain('item.dueAt');
    expect(adminDashboard).toContain('cp-overdue-badge');
    expect(adminReports).toContain('cp-overdue-badge');
    expect(adminReports).toContain('item.dueAt');
    expect(officerDashboard).toContain('cp-overdue-badge');
    expect(officerDashboard).toContain('item.dueAt');
    expect(officerWork).toContain('cp-overdue-badge');
    expect(officerWork).toContain('item.dueAt');
  });

  it('shows the priority chip on community screens', () => {
    expect(source('community/community-issue-card.component.ts')).toContain('cp-priority-chip');
    expect(source('community/community-issue-page.component.ts')).toContain('cp-priority-chip');
    expect(source('reporting/duplicate-suggestions.component.ts')).toContain('cp-priority-chip');
  });
});
