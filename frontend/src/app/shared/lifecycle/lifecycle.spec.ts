import { provideZonelessChangeDetection } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { TranslocoService } from '@jsverse/transloco';
import { provideTestTransloco, seedTranslations } from '../../../testing/transloco-testing';
import { PreferenceService } from '../../core/preferences/preference.service';
import { CpActionPanelComponent } from './cp-action-panel.component';
import { CpProgressMeterComponent } from './cp-progress-meter.component';
import { CpStepperComponent } from './cp-stepper.component';
import { CpTimelineComponent } from './cp-timeline.component';

const translations = {
  timeline: { REPORTED: 'Reported', WORK_STARTED: 'Work started', DELETED: 'Deleted' },
  status: {
    chip: {
      REPORTED: 'Awaiting review',
      ASSIGNED: 'Assigned',
      IN_PROGRESS: 'In progress',
      RESOLVED: 'Ready to verify',
      CLOSED: 'Verified closed',
      REJECTED: 'Rejected',
    },
  },
  stepper: {
    label: 'Progress stages',
    stage: {
      submitted: 'Submitted',
      assigned: 'Assigned',
      inProgress: 'Work in progress',
      repairDone: 'Repair done',
      verifiedClosed: 'Verified closed',
      rejected: 'Rejected',
    },
    state: {
      completed: 'completed',
      current: 'current',
      notReached: 'not reached',
      rejected: 'rejected',
    },
  },
  panels: { confirm: 'Is the issue fixed?' },
  progress: { explanation: 'Shows the stage reached, not time remaining.' },
};

describe('lifecycle components (IMP-095)', () => {
  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [
        CpTimelineComponent,
        CpStepperComponent,
        CpProgressMeterComponent,
        CpActionPanelComponent,
      ],
      providers: [
        provideZonelessChangeDetection(),
        PreferenceService,
        ...provideTestTransloco(translations),
      ],
    }).compileComponents();
    seedTranslations(TestBed.inject(TranslocoService), translations);
  });

  it('omits actor and note slots in the public timeline and filters deleted events', () => {
    const fixture = TestBed.createComponent(CpTimelineComponent);
    fixture.componentRef.setInput('variant', 'public');
    fixture.componentRef.setInput('events', [
      {
        code: 'REPORTED',
        status: 'REPORTED',
        note: 'secret',
        actorDisplayName: 'Ada',
        occurredAt: '2026-01-01T10:00:00Z',
      },
      {
        code: 'DELETED',
        status: 'REPORTED',
        occurredAt: '2026-01-02T10:00:00Z',
      },
    ]);
    fixture.detectChanges();
    const text = (fixture.nativeElement as HTMLElement).textContent ?? '';
    expect(text).toContain('Reported');
    expect(text).not.toContain('secret');
    expect(text).not.toContain('Ada');
    expect(text).not.toContain('Deleted');
    expect((fixture.nativeElement as HTMLElement).querySelector('.cp-timeline__note')).toBeNull();
    expect((fixture.nativeElement as HTMLElement).querySelector('.cp-timeline__actor')).toBeNull();
  });

  it('marks the current stepper stage and rejected path', () => {
    const assigned = TestBed.createComponent(CpStepperComponent);
    assigned.componentRef.setInput('status', 'ASSIGNED');
    assigned.detectChanges();
    const current = (assigned.nativeElement as HTMLElement).querySelector('[aria-current="step"]');
    expect(current?.textContent).toContain('Assigned');

    const rejected = TestBed.createComponent(CpStepperComponent);
    rejected.componentRef.setInput('status', 'REJECTED');
    rejected.detectChanges();
    expect((rejected.nativeElement as HTMLElement).textContent).toContain('Rejected');
    expect(
      (rejected.nativeElement as HTMLElement).querySelectorAll('[data-state="notReached"]').length,
    ).toBe(4);
  });

  it('exposes progress value text and visible percent', () => {
    const fixture = TestBed.createComponent(CpProgressMeterComponent);
    fixture.componentRef.setInput('percent', 25);
    fixture.detectChanges();
    const bar = (fixture.nativeElement as HTMLElement).querySelector('[role="progressbar"]')!;
    expect(bar.getAttribute('aria-valuenow')).toBe('25');
    expect((fixture.nativeElement as HTMLElement).textContent).toContain('25%');
  });

  it('renders an action panel only when the server allows the action', () => {
    const fixture = TestBed.createComponent(CpActionPanelComponent);
    fixture.componentRef.setInput('actionId', 'confirm');
    fixture.componentRef.setInput('actions', ['delete']);
    fixture.componentRef.setInput('titleKey', 'panels.confirm');
    fixture.detectChanges();
    expect((fixture.nativeElement as HTMLElement).querySelector('section')).toBeNull();

    fixture.componentRef.setInput('actions', ['confirm']);
    fixture.detectChanges();
    expect((fixture.nativeElement as HTMLElement).querySelector('section')).toBeTruthy();
    expect((fixture.nativeElement as HTMLElement).textContent).toContain('Is the issue fixed?');
  });
});
