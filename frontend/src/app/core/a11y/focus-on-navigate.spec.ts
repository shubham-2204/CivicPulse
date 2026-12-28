import { Component, provideZonelessChangeDetection } from '@angular/core';
import { type ComponentFixture, TestBed } from '@angular/core/testing';
import { Title } from '@angular/platform-browser';
import { provideRouter, Router, RouterOutlet } from '@angular/router';
import { TRANSLOCO_LOADER, TranslocoPipe, type Translation } from '@jsverse/transloco';
import { Observable, of, Subject } from 'rxjs';
import { provideTestTransloco } from '../../../testing/transloco-testing';
import { FocusOnNavigate } from './focus-on-navigate';

const translations = {
  app: { name: 'CivicPulse' },
  page: { home: 'Home', reports: 'My reports' },
};

@Component({
  selector: 'cp-focus-shell',
  imports: [RouterOutlet],
  template: `<main><router-outlet /></main>`,
})
class FocusShellComponent {}

@Component({
  selector: 'cp-focus-home',
  imports: [TranslocoPipe],
  template: `<h1>{{ 'page.home' | transloco }}</h1>`,
})
class FocusHomeComponent {}

@Component({
  selector: 'cp-focus-reports',
  imports: [TranslocoPipe],
  template: `<h1>{{ 'page.reports' | transloco }}</h1>
    <button type="button">Filter</button>`,
})
class FocusReportsComponent {}

@Component({
  selector: 'cp-focus-empty',
  template: `<p>Loading…</p>`,
})
class FocusEmptyComponent {}

function readAnnouncerText(): string {
  return document.querySelector('.cdk-live-announcer-element')?.textContent ?? '';
}

describe('FocusOnNavigate', () => {
  let fixture: ComponentFixture<FocusShellComponent>;
  let router: Router;
  let title: Title;
  let translationSource: Observable<Translation>;

  beforeEach(async () => {
    translationSource = of(translations);
    await TestBed.configureTestingModule({
      imports: [FocusShellComponent],
      providers: [
        provideZonelessChangeDetection(),
        provideRouter([
          { path: '', component: FocusHomeComponent },
          { path: 'reports', component: FocusReportsComponent },
          { path: 'empty', component: FocusEmptyComponent },
        ]),
        ...provideTestTransloco(translations),
        {
          provide: TRANSLOCO_LOADER,
          useValue: { getTranslation: () => translationSource },
        },
      ],
    }).compileComponents();

    fixture = TestBed.createComponent(FocusShellComponent);
    router = TestBed.inject(Router);
    title = TestBed.inject(Title);
    title.setTitle('CivicPulse');
    TestBed.inject(FocusOnNavigate).start();
  });

  async function navigate(url: string): Promise<void> {
    await router.navigateByUrl(url);
    await fixture.whenStable();
  }

  async function expectAnnounced(text: string): Promise<void> {
    await vi.waitFor(() => expect(readAnnouncerText()).toBe(text));
  }

  function focusFilterControl(): HTMLButtonElement {
    const host: HTMLElement = fixture.nativeElement;
    const control = host.querySelector('button');
    if (!control) {
      throw new Error('Filter control is not rendered');
    }
    control.focus();
    return control;
  }

  it('focuses, titles and announces the heading of each new route', async () => {
    await navigate('/');
    expect(document.activeElement?.textContent?.trim()).toBe('Home');
    expect(title.getTitle()).toBe('Home · CivicPulse');
    await expectAnnounced('Home');

    await navigate('/reports');
    expect(document.activeElement?.textContent?.trim()).toBe('My reports');
    expect(title.getTitle()).toBe('My reports · CivicPulse');
    await expectAnnounced('My reports');
  });

  it.each(['/reports?status=REPORTED', '/reports#filters'])(
    'keeps focus on the current control when navigating to %s',
    async (url) => {
      await navigate('/reports');
      const control = focusFilterControl();

      await navigate(url);

      expect(document.activeElement).toBe(control);
    },
  );

  it('waits for translations before focusing and titling the heading', async () => {
    const pendingTranslations = new Subject<Translation>();
    translationSource = pendingTranslations;
    await navigate('/reports');
    expect(title.getTitle()).toBe('CivicPulse');

    pendingTranslations.next(translations);
    pendingTranslations.complete();
    await fixture.whenStable();

    expect(document.activeElement?.textContent?.trim()).toBe('My reports');
    expect(title.getTitle()).toBe('My reports · CivicPulse');
    await expectAnnounced('My reports');
  });

  it('only reports the latest route when navigations overlap', async () => {
    await router.navigateByUrl('/');
    await navigate('/reports');

    expect(document.activeElement?.textContent?.trim()).toBe('My reports');
    expect(title.getTitle()).toBe('My reports · CivicPulse');
    await expectAnnounced('My reports');
  });

  it('resets the title and drops the pending announcement when the new route has no heading', async () => {
    vi.useFakeTimers({ toFake: ['setTimeout', 'clearTimeout'] });
    try {
      await navigate('/reports');

      await navigate('/empty');
      vi.runOnlyPendingTimers();

      expect(title.getTitle()).toBe('CivicPulse');
      expect(readAnnouncerText()).toBe('');
    } finally {
      vi.useRealTimers();
    }
  });
});
