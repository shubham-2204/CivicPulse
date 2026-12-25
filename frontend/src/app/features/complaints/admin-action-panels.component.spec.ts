import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { provideZonelessChangeDetection } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { provideTestTransloco } from '../../../testing/transloco-testing';
import { AdminActionPanelsComponent } from './admin-action-panels.component';

const i18n = {
  actions: {
    assignTitle: 'Assign the right team',
    department: 'Department',
    officer: 'Officer',
    assignReason: 'Reason',
    assignSubmit: 'Assign report',
    rejectTitle: 'Reject this report',
    rejectExplain: 'reason',
    rejectReason: 'Reason',
    rejectSubmit: 'Reject with reason',
    noEnabledOfficer: 'No enabled officer',
    officersLink: 'Officers',
    actionFailed: 'fail',
  },
  forms: { required: '*', choose: 'Choose' },
  common: { sending: 'Sending' },
  catalogue: { departments: { ROADS: 'Roads' } },
  errors: {
    NOTE_REQUIRED_REASON: 'note',
    OFFICER_INVALID: 'officer',
    DEPARTMENT_INVALID: 'dept',
  },
};

describe('AdminActionPanelsComponent (IMP-138)', () => {
  beforeEach(() => {
    TestBed.configureTestingModule({
      imports: [AdminActionPanelsComponent],
      providers: [
        provideZonelessChangeDetection(),
        provideHttpClient(),
        provideHttpClientTesting(),
        provideRouter([]),
        provideTestTransloco(i18n),
      ],
    });
  });

  it('shows assign and reject only when the server allows them', async () => {
    const fixture = TestBed.createComponent(AdminActionPanelsComponent);
    fixture.componentRef.setInput('complaintId', 4);
    fixture.componentRef.setInput('departmentId', 1);
    fixture.componentRef.setInput('actions', ['assign', 'reject']);
    fixture.detectChanges();
    const http = TestBed.inject(HttpTestingController);
    http.expectOne('/api/v1/catalogue').flush({
      departments: [{ id: 1, code: 'ROADS', name: 'Roads', enabled: true }],
      categories: [],
    });
    await fixture.whenStable();
    http
      .expectOne((req) => req.url.includes('/api/v1/admin/officers'))
      .flush({
        items: [
          {
            id: 5,
            displayName: 'Desk Officer',
            email: 'desk@example.com',
            department: { id: 1, name: 'Roads' },
            enabled: true,
            createdAt: '2026-01-01T00:00:00Z',
          },
        ],
      });
    await fixture.whenStable();
    fixture.detectChanges();
    const text = fixture.nativeElement.textContent as string;
    expect(text).toContain('Assign the right team');
    expect(text).toContain('Reject this report');
    expect(text).toContain('Desk Officer');
    http.verify();
  });

  it('hides panels when actions are empty', () => {
    const fixture = TestBed.createComponent(AdminActionPanelsComponent);
    fixture.componentRef.setInput('complaintId', 4);
    fixture.componentRef.setInput('departmentId', 1);
    fixture.componentRef.setInput('actions', []);
    fixture.detectChanges();
    const http = TestBed.inject(HttpTestingController);
    expect(fixture.nativeElement.textContent).not.toContain('Assign the right team');
    expect(fixture.nativeElement.textContent).not.toContain('Reject this report');
    http.verify();
  });

  it('keeps the newest officer list when an earlier department response arrives last', async () => {
    const fixture = TestBed.createComponent(AdminActionPanelsComponent);
    fixture.componentRef.setInput('complaintId', 4);
    fixture.componentRef.setInput('departmentId', 1);
    fixture.componentRef.setInput('actions', ['assign', 'reject']);
    fixture.detectChanges();
    const http = TestBed.inject(HttpTestingController);
    http.expectOne('/api/v1/catalogue').flush({
      departments: [
        { id: 1, code: 'ROADS', name: 'Roads', enabled: true },
        { id: 2, code: 'WATER', name: 'Water', enabled: true },
        { id: 3, code: 'LIGHTS', name: 'Lights', enabled: true },
      ],
      categories: [],
    });
    await fixture.whenStable();
    http
      .expectOne((req) => req.url.includes('/api/v1/admin/officers'))
      .flush({
        items: [
          {
            id: 5,
            displayName: 'Desk Officer',
            email: 'desk@example.com',
            department: { id: 1, name: 'Roads' },
            enabled: true,
            createdAt: '2026-01-01T00:00:00Z',
          },
        ],
      });
    await fixture.whenStable();

    fixture.componentInstance.assignForm.controls.departmentId.setValue('2');
    const first = http.expectOne(
      (req) => req.url.includes('/api/v1/admin/officers') && req.params.get('departmentId') === '2',
    );
    fixture.componentInstance.assignForm.controls.departmentId.setValue('3');
    expect(first.cancelled).toBe(true);
    http
      .expectOne(
        (req) =>
          req.url.includes('/api/v1/admin/officers') && req.params.get('departmentId') === '3',
      )
      .flush({
        items: [
          {
            id: 9,
            displayName: 'Newest Desk Officer',
            email: 'newest@example.com',
            department: { id: 3, name: 'Lights' },
            enabled: true,
            createdAt: '2026-01-01T00:00:00Z',
          },
        ],
      });
    await fixture.whenStable();
    fixture.detectChanges();
    expect(fixture.componentInstance.officers()[0]?.displayName).toBe('Newest Desk Officer');
    http.verify();
  });
});
