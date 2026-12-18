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
  timeline: { REPORTED: 'Reported' },
  tags: { anonymous: 'Anonymous' },
  common: { loading: 'Loading', sending: 'Sending', notAvailable: 'n/a' },
  forms: { required: '(required)' },
  media: { viewerTitle: 'Photo', original: 'Original' },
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
    http.verify();
  });
});
