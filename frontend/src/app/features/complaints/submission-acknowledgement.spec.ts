import { provideZonelessChangeDetection } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { provideTestTransloco } from '../../../testing/transloco-testing';
import { SubmissionAcknowledgementComponent } from './submission-acknowledgement.component';

describe('SubmissionAcknowledgementComponent (IMP-125)', () => {
  beforeEach(() => {
    TestBed.configureTestingModule({
      imports: [SubmissionAcknowledgementComponent],
      providers: [
        provideZonelessChangeDetection(),
        provideRouter([]),
        provideTestTransloco({
          ack: {
            title: 'Submitted',
            body: 'Keep it',
            reference: 'Reference',
            department: 'Department',
            dueAt: 'Due',
            copy: 'Copy',
            copied: 'Copied',
            print: 'Print',
            trackPublic: 'Track',
          },
          common: { sending: 'Sending' },
        }),
      ],
    });
  });

  it('renders reference and copy control', () => {
    const fixture = TestBed.createComponent(SubmissionAcknowledgementComponent);
    fixture.componentRef.setInput('data', {
      complaintId: 1,
      reference: 'CP-2026-ABCDEF123456',
      departmentName: 'Roads',
      dueAt: '2026-12-20T00:00:00Z',
    });
    fixture.detectChanges();
    expect(fixture.nativeElement.textContent).toContain('CP-2026-ABCDEF123456');
    expect(fixture.nativeElement.textContent).toContain('Roads');
  });

  it('shows Copied after the reference is written to the clipboard', async () => {
    const writeText = vi.fn().mockResolvedValue(undefined);
    Object.defineProperty(navigator, 'clipboard', {
      configurable: true,
      value: { writeText },
    });

    const fixture = TestBed.createComponent(SubmissionAcknowledgementComponent);
    fixture.componentRef.setInput('data', {
      complaintId: 1,
      reference: 'CP-2026-ABCDEF123456',
      departmentName: 'Roads',
      dueAt: '2026-12-20T00:00:00Z',
    });
    fixture.detectChanges();

    const copy = Array.from((fixture.nativeElement as HTMLElement).querySelectorAll('button')).find(
      (el) => el.textContent?.includes('Copy'),
    ) as HTMLButtonElement;
    copy.click();
    await fixture.whenStable();
    fixture.detectChanges();

    expect(writeText).toHaveBeenCalledWith('CP-2026-ABCDEF123456');
    expect(fixture.nativeElement.textContent).toContain('Copied');
  });
});
