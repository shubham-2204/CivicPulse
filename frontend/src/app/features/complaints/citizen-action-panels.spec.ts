import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { provideZonelessChangeDetection } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import en from '../../../assets/i18n/en.json';
import hi from '../../../assets/i18n/hi.json';
import { provideTestTransloco } from '../../../testing/transloco-testing';
import { CitizenActionPanelsComponent } from './citizen-action-panels.component';

const i18n = {
  actions: {
    confirmTitle: 'Confirm',
    confirmExplain: 'Explain confirm',
    confirmClose: 'Confirm and close',
    confirmSuccess: 'Closed',
    reopenTitle: 'Reopen',
    reopenExplain: 'Explain reopen',
    reopenReason: 'Reason',
    reopenReasonInvalid: 'Invalid reason',
    reopenSubmit: 'Reopen report',
    reopenSuccess: 'Reopened',
    deleteTitle: 'Delete',
    deleteExplain: 'Explain delete',
    deleteSubmit: 'Delete report',
    actionFailed: 'Failed',
    deleteFailed: 'Delete failed',
  },
  dialogs: {
    deleteTitle: 'Delete this report?',
    deleteBody: 'You can restore it later from Deleted reports.',
    confirm: 'Confirm',
    cancel: 'Cancel',
  },
  common: { sending: 'Sending' },
  forms: { required: '(required)' },
};

describe('CitizenActionPanelsComponent (IMP-128)', () => {
  beforeEach(() => {
    TestBed.configureTestingModule({
      imports: [CitizenActionPanelsComponent],
      providers: [
        provideZonelessChangeDetection(),
        provideHttpClient(),
        provideHttpClientTesting(),
        provideRouter([]),
        provideTestTransloco(i18n),
      ],
    });
  });

  it('renders delete panel only when actions include delete', () => {
    const fixture = TestBed.createComponent(CitizenActionPanelsComponent);
    fixture.componentRef.setInput('complaintId', 3);
    fixture.componentRef.setInput('actions', ['delete']);
    fixture.detectChanges();
    const text = fixture.nativeElement.textContent as string;
    expect(text).toContain('Delete report');
    expect(text).not.toContain('Confirm and close');
  });

  it('emits deleted only after the API confirms the delete (G-03)', async () => {
    const fixture = TestBed.createComponent(CitizenActionPanelsComponent);
    fixture.componentRef.setInput('complaintId', 3);
    fixture.componentRef.setInput('actions', ['delete']);
    fixture.detectChanges();
    const deleted = vi.fn();
    fixture.componentInstance.deleted.subscribe(deleted);
    fixture.componentInstance.openDeleteDialog();
    fixture.detectChanges();
    expect(fixture.nativeElement.textContent).toContain('Delete this report?');
    expect(fixture.nativeElement.textContent).toContain(
      'You can restore it later from Deleted reports.',
    );

    const confirm = Array.from(
      (fixture.nativeElement as HTMLElement).querySelectorAll('.cp-dialog button'),
    ).find((el) => el.textContent?.includes('Delete report')) as HTMLButtonElement;
    confirm.click();
    fixture.detectChanges();
    expect(deleted).not.toHaveBeenCalled();
    expect(fixture.componentInstance.deleteOpen()).toBe(true);
    expect(fixture.nativeElement.textContent).toContain('Delete this report?');
    const http = TestBed.inject(HttpTestingController);
    http
      .expectOne('/api/v1/complaints/3/delete')
      .flush({ id: 3, status: 'REPORTED', updatedAt: '2026-01-02T00:00:00Z' });
    await fixture.whenStable();
    fixture.detectChanges();
    expect(deleted).toHaveBeenCalledTimes(1);
    expect(fixture.componentInstance.deleteOpen()).toBe(false);
    http.verify();
  });

  it('keeps the citizen on the page with the delete error when it fails (G-03)', async () => {
    const fixture = TestBed.createComponent(CitizenActionPanelsComponent);
    fixture.componentRef.setInput('complaintId', 3);
    fixture.componentRef.setInput('actions', ['delete']);
    fixture.detectChanges();
    const deleted = vi.fn();
    fixture.componentInstance.deleted.subscribe(deleted);
    fixture.componentInstance.openDeleteDialog();
    const pending = fixture.componentInstance.deleteConfirmed();
    const http = TestBed.inject(HttpTestingController);
    http
      .expectOne('/api/v1/complaints/3/delete')
      .flush({ status: 400, title: 'Bad request' }, { status: 400, statusText: 'Bad Request' });
    await pending;
    fixture.detectChanges();
    expect(deleted).not.toHaveBeenCalled();
    expect(fixture.componentInstance.deleteOpen()).toBe(false);
    expect(fixture.componentInstance.inlineErrorKey()).toBe('actions.deleteFailed');
    expect(fixture.nativeElement.textContent).toContain('Delete failed');
    http.verify();
  });

  it('has English and Hindi wording for every delete message (G-03)', () => {
    const pick = (lang: typeof en) => [
      lang.dialogs.deleteTitle,
      lang.dialogs.deleteBody,
      lang.actions.deleteSubmit,
      lang.actions.deleteFailed,
      lang.reports.noticeDeleted,
    ];
    const english = pick(en);
    const hindi = pick(hi);
    for (const [index, text] of english.entries()) {
      expect(text.trim().length).toBeGreaterThan(0);
      expect(hindi[index]).not.toBe(text);
      expect(hindi[index]).toMatch(/[\u0900-\u097F]/);
    }
  });

  it('posts confirm when allowed', async () => {
    const fixture = TestBed.createComponent(CitizenActionPanelsComponent);
    fixture.componentRef.setInput('complaintId', 9);
    fixture.componentRef.setInput('actions', ['confirm']);
    fixture.detectChanges();
    const button = Array.from(
      (fixture.nativeElement as HTMLElement).querySelectorAll('button'),
    ).find((el) => el.textContent?.includes('Confirm and close')) as HTMLButtonElement;
    button.click();
    const http = TestBed.inject(HttpTestingController);
    const req = http.expectOne('/api/v1/complaints/9/confirm');
    expect(req.request.method).toBe('POST');
    req.flush({ id: 9, status: 'CLOSED', updatedAt: '2026-01-02T00:00:00Z' });
    await fixture.whenStable();
    fixture.detectChanges();
    expect(fixture.nativeElement.textContent).toContain('Closed');
    http.verify();
  });
});
