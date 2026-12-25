import { provideHttpClient } from '@angular/common/http';
import {
  HttpTestingController,
  provideHttpClientTesting,
  type TestRequest,
} from '@angular/common/http/testing';
import { provideZonelessChangeDetection, signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { By } from '@angular/platform-browser';
import { ActivatedRoute, convertToParamMap, provideRouter, Router } from '@angular/router';
import { TranslocoService } from '@jsverse/transloco';
import { of, Subject } from 'rxjs';
import { PreferenceService } from '../../core/preferences/preference.service';
import { SessionService } from '../../core/session/session.service';
import { provideTestTransloco } from '../../../testing/transloco-testing';
import { CitizenActionPanelsComponent } from './citizen-action-panels.component';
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
    beforeAfterValueText: 'Showing {{percent}}% before',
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
    lastUpdate: 'Last update',
    awaitingAssignment: 'Awaiting assignment',
    resolvedAt: 'Resolved',
    closedAt: 'Closed',
    updated: 'Updated',
    copy: 'Copy reference',
    copied: 'Copied',
    print: 'Print acknowledgement',
    identityProtected: 'Reporter identity protected',
    identityProtectedBody: 'Identity protected body',
  },
  catalogue: {
    categories: { ROADS: 'Roads' },
    departments: { ROADS: 'Roads and Infrastructure' },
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
    deleteFailed: 'Delete failed, still active',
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
  timeline: {
    REPORTED: 'Reported',
    CITIZEN_CONFIRMED: 'Citizen confirmed',
    REOPENED: 'Reopened',
    systemNote: {
      REPORTED: 'Report submitted for review.',
      REPORTED_ANONYMOUS: 'Anonymous report submitted for review.',
      CITIZEN_CONFIRMED: 'Citizen verified the repair and closed the report.',
      DELETED: 'Report moved to deleted reports by its citizen.',
      RESTORED: 'Report restored by its citizen.',
    },
  },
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

const hiI18n = {
  ...i18n,
  timeline: {
    REPORTED: 'दर्ज की गई',
    CITIZEN_CONFIRMED: 'नागरिक द्वारा पुष्टि',
    REOPENED: 'पुनः खोली गई',
    systemNote: {
      REPORTED: 'शिकायत समीक्षा के लिए प्रस्तुत की गई।',
      REPORTED_ANONYMOUS: 'गुमनाम शिकायत समीक्षा के लिए प्रस्तुत की गई।',
      CITIZEN_CONFIRMED: 'नागरिक ने मरम्मत की पुष्टि कर शिकायत बंद की।',
      DELETED: 'नागरिक द्वारा शिकायत हटाई गई शिकायतों में भेजी गई।',
      RESTORED: 'नागरिक द्वारा शिकायत पुनः बहाल की गई।',
    },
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
        provideTestTransloco({ en: i18n, hi: hiI18n }),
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
    flushDetail(http, detail);
    await waitForDetail(fixture);
    const text = fixture.nativeElement.textContent as string;
    expect(text).toContain('CP-FIXED-REF');
    expect(text).toContain('Detail title here');
    expect(text).toContain('Large pothole');
    expect(text).toContain('Delete report');
    expect(text).toContain('You');
    expect(text).toContain('Awaiting assignment');
    expect(text).toContain('Copy reference');
    expect(text).toContain('Print acknowledgement');
    expect(text).toContain('Last update');
    http.verify();
  });

  it('shows Copied after the reference is written to the clipboard', async () => {
    const writeText = vi.fn().mockResolvedValue(undefined);
    Object.defineProperty(navigator, 'clipboard', {
      configurable: true,
      value: { writeText },
    });

    const fixture = TestBed.createComponent(ComplaintDetailPageComponent);
    fixture.detectChanges();
    const http = TestBed.inject(HttpTestingController);
    flushDetail(http, detail);
    await waitForDetail(fixture);

    const copy = Array.from((fixture.nativeElement as HTMLElement).querySelectorAll('button')).find(
      (el) => el.textContent?.includes('Copy reference'),
    ) as HTMLButtonElement;
    copy.click();
    await fixture.whenStable();
    fixture.detectChanges();

    expect(writeText).toHaveBeenCalledWith('CP-FIXED-REF');
    expect(fixture.nativeElement.textContent).toContain('Copied');
    http.verify();
  });

  async function confirmDeleteFromDetail(respond: (req: TestRequest) => void) {
    const fixture = TestBed.createComponent(ComplaintDetailPageComponent);
    fixture.detectChanges();
    const http = TestBed.inject(HttpTestingController);
    flushDetail(http, detail);
    await waitForDetail(fixture);
    const router = TestBed.inject(Router);
    const navigate = vi.spyOn(router, 'navigate').mockResolvedValue(true);
    const panels = fixture.debugElement.query(By.directive(CitizenActionPanelsComponent))
      .componentInstance as CitizenActionPanelsComponent;
    panels.openDeleteDialog();
    const pending = panels.deleteConfirmed();
    const req = http.expectOne('/api/v1/complaints/1/delete');
    expect(req.request.method).toBe('POST');
    respond(req);
    await pending;
    fixture.detectChanges();
    return { fixture, navigate, panels, http };
  }

  it('goes to /reports?tab=active&notice=deleted after a successful delete (G-03, AF-01)', async () => {
    const { navigate, panels } = await confirmDeleteFromDetail((req) =>
      req.flush({ id: 1, status: 'REPORTED', updatedAt: '2026-01-02T00:00:00Z' }),
    );
    expect(panels.deleteOpen()).toBe(false);
    expect(navigate).toHaveBeenCalledTimes(1);
    expect(navigate).toHaveBeenCalledWith(['/reports'], {
      queryParams: { tab: 'active', notice: 'deleted' },
    });
  });

  it('stays on the complaint with a localized error when delete fails (G-03)', async () => {
    const { fixture, navigate, panels } = await confirmDeleteFromDetail((req) =>
      req.flush(
        { status: 400, title: 'Bad request', code: 'DELETE_NOT_ALLOWED' },
        { status: 400, statusText: 'Bad Request' },
      ),
    );
    expect(navigate).not.toHaveBeenCalled();
    expect(panels.deleteOpen()).toBe(false);
    expect(fixture.nativeElement.textContent).toContain('Delete failed, still active');
  });

  it('shows Anonymous citizen to a non-owner viewer (IMP-149)', async () => {
    const fixture = TestBed.createComponent(ComplaintDetailPageComponent);
    fixture.detectChanges();
    const http = TestBed.inject(HttpTestingController);
    flushDetail(http, {
      ...detail,
      anonymous: true,
      reportedBy: 'ANONYMOUS',
      actions: [],
    });
    await waitForDetail(fixture);
    const text = fixture.nativeElement.textContent as string;
    expect(text).toContain('Anonymous citizen');
    expect(text).toContain('Reporter identity protected');
    expect(text).not.toContain('secret-reporter');
    http.verify();
  });

  it('shows Closed officer state with latest repair before and after (IMP-148)', async () => {
    const fixture = TestBed.createComponent(ComplaintDetailPageComponent);
    fixture.detectChanges();
    const http = TestBed.inject(HttpTestingController);
    flushDetail(http, {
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
    await waitForDetail(fixture);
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
    flushDetail(http, {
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
    await waitForDetail(fixture);
    const root = fixture.nativeElement as HTMLElement;
    expect(root.textContent).toContain('Keep the citizen updated');
    expect(root.textContent).toContain('Submit the repair');
    expect(root.textContent).toContain('Repair is incomplete near the gate.');
    const after = root.querySelector('.cp-ba__img') as HTMLImageElement;
    expect(after.getAttribute('src')).toBe('/api/v1/complaints/1/evidence/2');
    http.verify();
  });

  it('renders distinct Hindi REPORTED note variants by anonymous flag without revealing identity (DBO-07)', async () => {
    const transloco = TestBed.inject(TranslocoService);
    transloco.setActiveLang('hi');

    const http = TestBed.inject(HttpTestingController);
    const fixture = TestBed.createComponent(ComplaintDetailPageComponent);
    fixture.detectChanges();

    flushDetail(http, {
      ...detail,
      anonymous: false,
      reportedBy: 'Ananya Sharma',
      timeline: [
        {
          id: 1,
          eventCode: 'REPORTED',
          toStatus: 'REPORTED',
          note: 'Report submitted for review.',
          noteKind: 'SYSTEM',
          subjectName: null,
          actorName: 'Ananya Sharma',
          actorIsAnonymous: false,
          createdAt: '2026-01-01T00:00:00Z',
        },
      ],
    });
    await waitForDetail(fixture);
    const namedRoot = fixture.nativeElement as HTMLElement;
    expect(namedRoot.textContent).toContain('शिकायत समीक्षा के लिए प्रस्तुत की गई।');
    expect(namedRoot.textContent).not.toContain('गुमनाम शिकायत समीक्षा के लिए प्रस्तुत की गई।');

    fixture.componentInstance.detail.set({
      ...detail,
      anonymous: true,
      reportedBy: 'ANONYMOUS',
      timeline: [
        {
          id: 1,
          eventCode: 'REPORTED',
          toStatus: 'REPORTED',
          note: 'Anonymous report submitted for review.',
          noteKind: 'SYSTEM',
          subjectName: null,
          actorName: 'Anonymous citizen',
          actorIsAnonymous: true,
          createdAt: '2026-01-01T00:00:00Z',
        },
      ],
    } as never);
    fixture.detectChanges();
    expect(namedRoot.textContent).toContain('गुमनाम शिकायत समीक्षा के लिए प्रस्तुत की गई।');
    expect(namedRoot.textContent).not.toContain('Ananya Sharma');
    expect(namedRoot.textContent).toContain('Anonymous citizen');

    fixture.componentInstance.detail.set({
      ...detail,
      status: 'CLOSED',
      timeline: [
        {
          id: 2,
          eventCode: 'CITIZEN_CONFIRMED',
          toStatus: 'CLOSED',
          note: 'Citizen verified the repair and closed the report.',
          noteKind: 'SYSTEM',
          subjectName: null,
          actorName: 'Citizen',
          actorIsAnonymous: false,
          createdAt: '2026-01-02T00:00:00Z',
        },
        {
          id: 3,
          eventCode: 'REOPENED',
          toStatus: 'IN_PROGRESS',
          note: 'Citizen user note stays untouched.',
          noteKind: 'USER',
          subjectName: null,
          actorName: 'Citizen',
          actorIsAnonymous: false,
          createdAt: '2026-01-03T00:00:00Z',
        },
      ],
    } as never);
    fixture.detectChanges();
    expect(namedRoot.textContent).toContain('नागरिक ने मरम्मत की पुष्टि कर शिकायत बंद की।');
    expect(namedRoot.textContent).toContain('Citizen user note stays untouched.');
    http.verify();
  });

  it('keeps the newest complaint detail when an earlier response arrives last', async () => {
    const paramMap = new Subject<ReturnType<typeof convertToParamMap>>();
    TestBed.resetTestingModule();
    TestBed.configureTestingModule({
      imports: [ComplaintDetailPageComponent],
      providers: [
        provideZonelessChangeDetection(),
        provideHttpClient(),
        provideHttpClientTesting(),
        provideRouter([]),
        provideTestTransloco({ en: i18n, hi: hiI18n }),
        { provide: ActivatedRoute, useValue: { paramMap } },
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

    const fixture = TestBed.createComponent(ComplaintDetailPageComponent);
    const http = TestBed.inject(HttpTestingController);
    fixture.detectChanges();
    paramMap.next(convertToParamMap({ id: '1' }));
    const firstDetail = http.expectOne('/api/v1/complaints/1');
    const firstZones = http.expectOne('/api/v1/zones');
    paramMap.next(convertToParamMap({ id: '2' }));
    expect(firstDetail.cancelled).toBe(true);
    expect(firstZones.cancelled).toBe(true);
    http.expectOne('/api/v1/complaints/2').flush({ ...detail, id: 2, title: 'Newest title' });
    http.expectOne('/api/v1/zones').flush({
      zones: [],
      other: { code: 'OTHER', nameEn: 'Other areas', nameHi: 'अन्य क्षेत्र' },
    });
    await waitForDetail(fixture);
    expect(fixture.componentInstance.detail()?.title).toBe('Newest title');
    http.verify();
  });
});

function flushDetail(http: HttpTestingController, body: object): void {
  http.expectOne('/api/v1/complaints/1').flush(body);
  http.expectOne('/api/v1/zones').flush({
    zones: [],
    other: { code: 'OTHER', nameEn: 'Other areas', nameHi: 'अन्य क्षेत्र' },
  });
}

async function waitForDetail(fixture: {
  detectChanges: () => void;
  componentInstance: ComplaintDetailPageComponent;
}): Promise<void> {
  await vi.waitFor(() => {
    fixture.detectChanges();
    expect(fixture.componentInstance.loading()).toBe(false);
  });
}
