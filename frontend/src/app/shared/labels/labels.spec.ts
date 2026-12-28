import { provideZonelessChangeDetection } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { TranslocoService } from '@jsverse/transloco';
import { provideTestTransloco, seedTranslations } from '../../../testing/transloco-testing';
import { CpOverdueBadgeComponent } from './cp-overdue-badge.component';
import { type ComplaintPriority, CpPriorityChipComponent } from './cp-priority-chip.component';
import { CpStatusChipComponent, type ComplaintStatus } from './cp-status-chip.component';
import { CpTagComponent } from './cp-tag.component';

const en = {
  status: {
    OVERDUE: 'Overdue',
    chip: {
      REPORTED: 'Awaiting review',
      ASSIGNED: 'Assigned',
      IN_PROGRESS: 'In progress',
      RESOLVED: 'Ready to verify',
      CLOSED: 'Verified closed',
      REJECTED: 'Rejected',
    },
  },
  priority: { HIGH: 'High', MEDIUM: 'Medium', LOW: 'Low' },
  tags: { anonymous: 'Anonymous' },
};

const hi = {
  status: {
    OVERDUE: 'समयावधि पार',
    chip: {
      REPORTED: 'समीक्षा की प्रतीक्षा',
      ASSIGNED: 'सौंपा गया',
      IN_PROGRESS: 'कार्य प्रगति पर',
      RESOLVED: 'पुष्टि के लिए तैयार',
      CLOSED: 'सत्यापित व बंद',
      REJECTED: 'अस्वीकृत',
    },
  },
  priority: { HIGH: 'उच्च', MEDIUM: 'मध्यम', LOW: 'कम' },
  tags: { anonymous: 'गुमनाम' },
};

const statuses: ComplaintStatus[] = [
  'REPORTED',
  'ASSIGNED',
  'IN_PROGRESS',
  'RESOLVED',
  'CLOSED',
  'REJECTED',
];

const INACTIVE_BAR_OPACITY = '0.25';

describe('status and labelling', () => {
  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [
        CpStatusChipComponent,
        CpOverdueBadgeComponent,
        CpPriorityChipComponent,
        CpTagComponent,
      ],
      providers: [provideZonelessChangeDetection(), ...provideTestTransloco({ en, hi })],
    }).compileComponents();
    const transloco = TestBed.inject(TranslocoService);
    seedTranslations(transloco, en, 'en');
    transloco.setTranslation(hi, 'hi');
  });

  it('shows a text label for every status in English and Hindi', () => {
    const transloco = TestBed.inject(TranslocoService);
    for (const status of statuses) {
      expect(transloco.translate(`status.chip.${status}`, {}, 'en')).toBe(en.status.chip[status]);
      expect(transloco.translate(`status.chip.${status}`, {}, 'hi')).toBe(hi.status.chip[status]);

      const fixture = TestBed.createComponent(CpStatusChipComponent);
      fixture.componentRef.setInput('status', status);
      fixture.detectChanges();
      const text = (fixture.nativeElement as HTMLElement).textContent ?? '';
      expect(text).toContain(en.status.chip[status]);
      expect(
        (fixture.nativeElement as HTMLElement).querySelector('svg')?.getAttribute('aria-hidden'),
      ).toBe('true');
    }
  });

  it('shows overdue and priority labels in both languages', () => {
    const transloco = TestBed.inject(TranslocoService);
    expect(transloco.translate('status.OVERDUE', {}, 'en')).toBe(en.status.OVERDUE);
    expect(transloco.translate('status.OVERDUE', {}, 'hi')).toBe(hi.status.OVERDUE);

    const overdue = TestBed.createComponent(CpOverdueBadgeComponent);
    overdue.detectChanges();
    expect((overdue.nativeElement as HTMLElement).textContent).toContain(en.status.OVERDUE);

    for (const priority of ['HIGH', 'MEDIUM', 'LOW'] as const) {
      expect(transloco.translate(`priority.${priority}`, {}, 'en')).toBe(en.priority[priority]);
      expect(transloco.translate(`priority.${priority}`, {}, 'hi')).toBe(hi.priority[priority]);

      const fixture = TestBed.createComponent(CpPriorityChipComponent);
      fixture.componentRef.setInput('priority', priority);
      fixture.detectChanges();
      expect((fixture.nativeElement as HTMLElement).textContent).toContain(en.priority[priority]);
    }
  });

  it.each<{ priority: ComplaintPriority; bars: { d: string; opacity: string | null }[] }>([
    {
      priority: 'HIGH',
      bars: [{ d: 'M6 19V11M12 19V8M18 19V5', opacity: null }],
    },
    {
      priority: 'MEDIUM',
      bars: [
        { d: 'M6 19V11M12 19V8', opacity: null },
        { d: 'M18 19V5', opacity: INACTIVE_BAR_OPACITY },
      ],
    },
    {
      priority: 'LOW',
      bars: [
        { d: 'M6 19V11', opacity: null },
        { d: 'M12 19V8M18 19V5', opacity: INACTIVE_BAR_OPACITY },
      ],
    },
  ])('renders the $priority priority chip as a three-bar meter', ({ priority, bars }) => {
    const fixture = TestBed.createComponent(CpPriorityChipComponent);
    fixture.componentRef.setInput('priority', priority);
    fixture.detectChanges();

    const host: HTMLElement = fixture.nativeElement;
    const rendered = Array.from(host.querySelectorAll('svg path'), (path) => ({
      d: path.getAttribute('d'),
      opacity: path.getAttribute('opacity'),
    }));
    expect(rendered).toEqual(bars);
  });

  it('renders a neutral tag with its label', () => {
    const fixture = TestBed.createComponent(CpTagComponent);
    fixture.componentRef.setInput('labelKey', 'tags.anonymous');
    fixture.componentRef.setInput('icon', 'info');
    fixture.detectChanges();
    expect((fixture.nativeElement as HTMLElement).textContent).toContain('Anonymous');
  });
});
