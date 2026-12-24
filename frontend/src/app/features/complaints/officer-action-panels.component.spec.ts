import { provideHttpClient } from '@angular/common/http';
import { provideHttpClientTesting } from '@angular/common/http/testing';
import { provideZonelessChangeDetection, signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { PreferenceService } from '../../core/preferences/preference.service';
import { SessionService } from '../../core/session/session.service';
import { provideTestTransloco } from '../../../testing/transloco-testing';
import { OfficerActionPanelsComponent } from './officer-action-panels.component';

const i18n = {
  actions: {
    startTitle: 'Begin the repair',
    startExplain: 'plan',
    startPlan: 'Work plan',
    startSubmit: 'Start work',
    progressTitle: 'Keep the citizen updated',
    progressExplain: 'update',
    progressNote: 'Update',
    progressSubmit: 'Post update',
    resolveTitle: 'Submit the repair',
    resolveExplain: 'repair',
    resolveNote: 'What was repaired',
    resolveSubmit: 'Send for verification',
    actionFailed: 'fail',
  },
  forms: { required: '*' },
  common: { sending: 'Sending' },
  media: {
    uploaderHint: 'PNG or JPEG',
    chooseFile: 'Choose a file',
    useCamera: 'Use camera',
    replace: 'Replace',
    remove: 'Remove',
    original: 'Original',
  },
  errors: {
    NOTE_REQUIRED_UPDATE: 'note',
    PHOTO_MISSING: 'photo',
  },
};

describe('OfficerActionPanelsComponent (IMP-147)', () => {
  beforeEach(() => {
    TestBed.configureTestingModule({
      imports: [OfficerActionPanelsComponent],
      providers: [
        provideZonelessChangeDetection(),
        provideHttpClient(),
        provideHttpClientTesting(),
        provideRouter([]),
        provideTestTransloco(i18n),
        {
          provide: SessionService,
          useValue: {
            user: signal({ role: 'OFFICER' }),
            limits: signal({ photoMaxBytes: 5_242_880 }),
          },
        },
        {
          provide: PreferenceService,
          useValue: { language: signal('en'), theme: signal('system') },
        },
      ],
    });
  });

  it('shows start work only when the server allows start', () => {
    const fixture = TestBed.createComponent(OfficerActionPanelsComponent);
    fixture.componentRef.setInput('complaintId', 4);
    fixture.componentRef.setInput('actions', ['start']);
    fixture.detectChanges();
    const text = fixture.nativeElement.textContent as string;
    expect(text).toContain('Begin the repair');
    expect(text).not.toContain('Keep the citizen updated');
    expect(text).not.toContain('Submit the repair');
  });

  it('shows progress and resolve on in-progress work', () => {
    const fixture = TestBed.createComponent(OfficerActionPanelsComponent);
    fixture.componentRef.setInput('complaintId', 4);
    fixture.componentRef.setInput('actions', ['progress', 'resolve']);
    fixture.detectChanges();
    const text = fixture.nativeElement.textContent as string;
    expect(text).toContain('Keep the citizen updated');
    expect(text).toContain('Submit the repair');
    expect(text).not.toContain('Begin the repair');
  });

  it('hides panels when the citizen has already resolved the decision', () => {
    const fixture = TestBed.createComponent(OfficerActionPanelsComponent);
    fixture.componentRef.setInput('complaintId', 4);
    fixture.componentRef.setInput('actions', []);
    fixture.detectChanges();
    const text = fixture.nativeElement.textContent as string;
    expect(text).not.toContain('Begin the repair');
    expect(text).not.toContain('Keep the citizen updated');
    expect(text).not.toContain('Submit the repair');
  });
});
