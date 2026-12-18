import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { provideZonelessChangeDetection, signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { ActivatedRoute, convertToParamMap, provideRouter } from '@angular/router';
import { of } from 'rxjs';
import { PreferenceService } from '../../core/preference.service';
import { SessionService } from '../../core/session.service';
import { provideTestTransloco } from '../../testing/transloco-testing';
import { ComplaintDetailPageComponent } from './complaint-detail-page.component';

const detail = {
  id: 1,
  reference: 'CP-FIXED-REF',
  title: 'Detail title here',
  address: 'Near the main gate entrance',
  status: 'REPORTED',
  overdue: false,
  dueAt: '2026-01-01T00:00:00Z',
  createdAt: '2026-01-01T00:00:00Z',
  updatedAt: '2026-01-01T00:00:00Z',
  category: { id: 1, code: 'ROADS', name: 'Roads' },
  department: { id: 1, code: 'ROADS', name: 'Roads and Infrastructure' },
  zoneCode: 'OTHER',
  anonymous: false,
  assignedOfficerName: null,
  description: 'Large pothole causing traffic delay here',
  latitude: 26.9124,
  longitude: 75.7873,
  reportedBy: 'YOU',
  resolvedAt: null,
  closedAt: null,
  evidence: [
    {
      id: 1,
      purpose: 'ORIGINAL',
      contentType: 'image/jpeg',
      width: 64,
      height: 64,
      createdAt: '2026-01-01T00:00:00Z',
      url: '/api/v1/complaints/1/evidence/1',
    },
  ],
  timeline: [
    {
      id: 1,
      eventCode: 'REPORTED',
      toStatus: 'REPORTED',
      note: 'Report submitted for review.',
      noteKind: 'SYSTEM',
      subjectName: null,
      actorName: 'Citizen',
      actorIsAnonymous: false,
      createdAt: '2026-01-01T00:00:00Z',
    },
  ],
  actions: ['delete'],
};

const i18n = {
  complaints: { detailTitle: 'Complaint', loadFailed: 'fail' },
  detail: {
    facts: 'Details',
    evidence: 'Photographs',
    evidenceOriginal: 'Original',
    evidenceRepair: 'Repair',
    beforeAfter: 'Before and after',
    beforeAfterControl: 'Compare',
    before: 'Before',
    after: 'After',
    timeline: 'Timeline',
    location: 'Location',
    locationMap: 'Map',
    category: 'Category',
    department: 'Department',
    address: 'Address',
    zone: 'Zone',
    officer: 'Officer',
    reportedBy: 'Reported by',
    reportedYou: 'You',
    reportedAnonymous: 'Anonymous citizen',
    reportedRegistered: 'Registered citizen',
    createdAt: 'Created',
    dueAt: 'Due',
    resolvedAt: 'Resolved',
    closedAt: 'Closed',
    updated: 'Updated',
  },
  actions: {
    confirmTitle: 'Confirm',
    confirmExplain: 'c',
    confirmClose: 'Confirm and close',
    confirmSuccess: 'ok',
    reopenTitle: 'Reopen',
    reopenExplain: 'r',
    reopenReason: 'Reason',
    reopenReasonInvalid: 'bad',
    reopenSubmit: 'Reopen report',
    reopenSuccess: 'ok',
    deleteTitle: 'Delete',
    deleteExplain: 'd',
    deleteSubmit: 'Delete report',
    actionFailed: 'fail',
    startTitle: 'Begin the repair',
    startExplain: 's',
    startPlan: 'Plan',
    startSubmit: 'Start work',
    progressTitle: 'Keep the citizen updated',
    progressExplain: 'p',
    progressNote: 'Update',
    progressSubmit: 'Post update',
    resolveTitle: 'Submit the repair',
    resolveExplain: 'v',
    resolveNote: 'Repair',
    resolveSubmit: 'Send for verification',
  },
  dialogs: {
    deleteTitle: 'Delete?',
    deleteBody: 'Body',
    confirm: 'Confirm',
    cancel: 'Cancel',
  },
  status: {
    chip: {
      REPORTED: 'Reported',
      ASSIGNED: 'Assigned',
      IN_PROGRESS: 'In progress',
      RESOLVED: 'Resolved',
      CLOSED: 'Closed',
      REJECTED: 'Rejected',
    },
    OVERDUE: 'Overdue',
  },
  stepper: {
    label: 'Stages',
    stage: {
      submitted: 'Submitted',
      assigned: 'Assigned',
      inProgress: 'In progress',
      repairDone: 'Repair',
      verifiedClosed: 'Closed',
      rejected: 'Rejected',
    },
    state: {
      completed: 'done',
      current: 'now',
      notReached: 'later',
      rejected: 'rejected',
    },
  },
  timeline: { REPORTED: 'Reported', CITIZEN_CONFIRMED: 'Citizen confirmed', REOPENED: 'Reopened' },
  media: {
    uploaderHint: 'PNG or JPEG',
    chooseFile: 'Choose a file',
    useCamera: 'Use camera',
    replace: 'Replace',
    remove: 'Remove',
    original: 'Original',
    viewerTitle: 'Photo',
  },
  tags: { anonymous: 'Anonymous' },
  common: { loading: 'Loading', sending: 'Sending', notAvailable: 'n/a' },
  forms: { required: '(required)' },
  ack: {
    title: 'Ack',
    body: 'Body',
    reference: 'Ref',
    department: 'Dept',
    dueAt: 'Due',
    copy: 'Copy',
    copied: 'Copied',
    print: 'Print',
    trackPublic: 'Track',
  },
};

describe('ComplaintDetailPageComponent (IMP-127)', () => {
  beforeEach(() => {
    TestBed.configureTestingModule({
      imports: [ComplaintDetailPageComponent],
      providers: [
        provideZonelessChangeDetection(),
        provideHttpClient(),
        provideHttpClientTesting(),
        provideRouter([]),
        provideTestTransloco(i18n),
        {
          provide: ActivatedRoute,
          useValue: { paramMap: of(convertToParamMap({ id: '1' })) },
        },
        {
          provide: SessionService,
          useValue: {
            user: signal({ role: 'CITIZEN' }),
            limits: signal({}),
            maps: signal({
              street: {
                urlTemplate: 'https://tile.openstreetmap.org/{z}/{x}/{y}.png',
                attribution: '© OSM',
                maxZoom: 19,
              },
              satellite: {
                urlTemplate: 'https://tile.openstreetmap.org/{z}/{x}/{y}.png',
                attribution: '© OSM',
                maxZoom: 19,
              },
            }),
            city: signal({ name: 'Jaipur', centre: { lat: 26.9, lon: 75.7 }, defaultRadiusKm: 5 }),
          },
        },
        {
          provide: PreferenceService,
          useValue: { language: signal('en'), theme: signal('system') },
        },
      ],
    });
  });

  it('loads detail facts, timeline and delete action', async () => {
    const fixture = TestBed.createComponent(ComplaintDetailPageComponent);
    fixture.detectChanges();
    const http = TestBed.inject(HttpTestingController);
    http.expectOne('/api/v1/complaints/1').flush(detail);
    await fixture.whenStable();
    fixture.detectChanges();
    const text = fixture.nativeElement.textContent as string;
    expect(text).toContain('CP-FIXED-REF');
    expect(text).toContain('Detail title here');
    expect(text).toContain('Large pothole');
    expect(text).toContain('Delete report');
    expect(text).toContain('You');
    http.verify();
  });

  it('shows Anonymous citizen to a non-owner viewer (IMP-149)', async () => {
    const fixture = TestBed.createComponent(ComplaintDetailPageComponent);
    fixture.detectChanges();
    const http = TestBed.inject(HttpTestingController);
    http.expectOne('/api/v1/complaints/1').flush({
      ...detail,
      anonymous: true,
      reportedBy: 'ANONYMOUS',
      actions: [],
    });
    await fixture.whenStable();
    fixture.detectChanges();
    const text = fixture.nativeElement.textContent as string;
    expect(text).toContain('Anonymous citizen');
    expect(text).not.toContain('secret-reporter');
    http.verify();
  });

  it('shows Closed officer state with latest repair before and after (IMP-148)', async () => {
    const fixture = TestBed.createComponent(ComplaintDetailPageComponent);
    fixture.detectChanges();
    const http = TestBed.inject(HttpTestingController);
    http.expectOne('/api/v1/complaints/1').flush({
      ...detail,
      status: 'CLOSED',
      closedAt: '2026-01-03T00:00:00Z',
      actions: [],
      evidence: [
        ...detail.evidence,
        {
          id: 2,
          purpose: 'REPAIR',
          contentType: 'image/jpeg',
          width: 64,
          height: 64,
          createdAt: '2026-01-02T00:00:00Z',
          url: '/api/v1/complaints/1/evidence/2',
        },
        {
          id: 3,
          purpose: 'REPAIR',
          contentType: 'image/jpeg',
          width: 64,
          height: 64,
          createdAt: '2026-01-03T00:00:00Z',
          url: '/api/v1/complaints/1/evidence/3',
        },
      ],
      timeline: [
        ...detail.timeline,
        {
          id: 2,
          eventCode: 'CITIZEN_CONFIRMED',
          toStatus: 'CLOSED',
          note: 'Citizen confirmed the repair.',
          noteKind: 'USER',
          subjectName: null,
          actorName: 'Citizen',
          actorIsAnonymous: false,
          createdAt: '2026-01-03T00:00:00Z',
        },
      ],
    });
    await fixture.whenStable();
    fixture.detectChanges();
    const root = fixture.nativeElement as HTMLElement;
    expect(root.textContent).toContain('Citizen confirmed the repair.');
    expect(root.textContent).not.toContain('Begin the repair');
    expect(root.textContent).not.toContain('Submit the repair');
    const after = root.querySelector('.cp-ba__img') as HTMLImageElement;
    expect(after.getAttribute('src')).toBe('/api/v1/complaints/1/evidence/3');
    http.verify();
  });

  it('shows reopened in-progress officer panels with latest repair (IMP-148)', async () => {
    const fixture = TestBed.createComponent(ComplaintDetailPageComponent);
    fixture.detectChanges();
    const http = TestBed.inject(HttpTestingController);
    http.expectOne('/api/v1/complaints/1').flush({
      ...detail,
      status: 'IN_PROGRESS',
      assignedOfficerName: 'Desk Officer',
      actions: ['progress', 'resolve'],
      evidence: [
        ...detail.evidence,
        {
          id: 2,
          purpose: 'REPAIR',
          contentType: 'image/jpeg',
          width: 64,
          height: 64,
          createdAt: '2026-01-02T00:00:00Z',
          url: '/api/v1/complaints/1/evidence/2',
        },
      ],
      timeline: [
        ...detail.timeline,
        {
          id: 2,
          eventCode: 'REOPENED',
          toStatus: 'IN_PROGRESS',
          note: 'Repair is incomplete near the gate.',
          noteKind: 'USER',
          subjectName: null,
          actorName: 'Citizen',
          actorIsAnonymous: false,
          createdAt: '2026-01-03T00:00:00Z',
        },
      ],
    });
    await fixture.whenStable();
    fixture.detectChanges();
    const root = fixture.nativeElement as HTMLElement;
    expect(root.textContent).toContain('Keep the citizen updated');
    expect(root.textContent).toContain('Submit the repair');
    expect(root.textContent).toContain('Repair is incomplete near the gate.');
    const after = root.querySelector('.cp-ba__img') as HTMLImageElement;
    expect(after.getAttribute('src')).toBe('/api/v1/complaints/1/evidence/2');
    http.verify();
  });
});
