import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { provideZonelessChangeDetection } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { provideTestTransloco } from '../../testing/transloco-testing';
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
