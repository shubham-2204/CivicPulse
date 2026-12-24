import { LiveAnnouncer } from '@angular/cdk/a11y';
import { Component, provideZonelessChangeDetection } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { Title } from '@angular/platform-browser';
import { provideRouter, Router } from '@angular/router';
import { TranslocoService } from '@jsverse/transloco';
import { provideTestTransloco, seedTranslations } from '../../../testing/transloco-testing';
import { FocusOnNavigate } from './focus-on-navigate';

@Component({
  selector: 'cp-focus-host',
  template: `<main><h1>Home</h1></main>`,
})
class FocusHostComponent {}

describe('FocusOnNavigate (IMP-099)', () => {
  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [FocusHostComponent],
      providers: [
        provideZonelessChangeDetection(),
        provideRouter([{ path: '', component: FocusHostComponent }]),
        FocusOnNavigate,
        {
          provide: LiveAnnouncer,
          useValue: { announce: vi.fn().mockResolvedValue(undefined) },
        },
        ...provideTestTransloco({ app: { name: 'CivicPulse' } }),
      ],
    }).compileComponents();
    seedTranslations(TestBed.inject(TranslocoService), { app: { name: 'CivicPulse' } });
  });

  it('focuses the main h1 and updates the document title', async () => {
    document.body.innerHTML = '<main><h1>Home</h1></main>';
    const focus = TestBed.inject(FocusOnNavigate);
    focus.start();
    await TestBed.inject(Router).navigateByUrl('/');
    await Promise.resolve();
    await Promise.resolve();
    expect(document.activeElement?.textContent).toContain('Home');
    expect(TestBed.inject(Title).getTitle()).toBe('Home · CivicPulse');
    expect(TestBed.inject(LiveAnnouncer).announce).toHaveBeenCalledWith('Home', 'polite');
  });
});
