import { provideZonelessChangeDetection } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { convertToParamMap, provideRouter, ActivatedRoute } from '@angular/router';
import { TranslocoService } from '@jsverse/transloco';
import { of } from 'rxjs';
import { provideTestTransloco, seedTranslations } from '../../../testing/transloco-testing';
import { ErrorPageComponent } from './error-page.component';
import { ERROR_PAGE_KINDS, errorPageSpec } from './error-page.kinds';

const translations = {
  errors: {
    ROLE_NOT_ALLOWED: 'Use the workspace assigned to your account.',
    REPORT_NOT_AVAILABLE: 'This report is not available to your account.',
    CSRF_INVALID: 'We could not verify this request. Reload the page and try again.',
    PAGE_NOT_FOUND: 'Check the address or return to the home page.',
    REPORT_NOT_FOUND: 'This report could not be found.',
    STATUS_CONFLICT:
      "This action is not available for the report's current status. Reload the report to see the latest update.",
    VALIDATION_FAILED: 'Check the highlighted fields.',
    PAYLOAD_TOO_LARGE: 'Choose an image smaller than 5 MB.',
    SERVICE_UNAVAILABLE: 'We could not save or load your information. Please try again shortly.',
    INTERNAL_ERROR: 'Please try again in a moment.',
    page: {
      wrongRoleTitle: 'This page needs a different permission',
      actionFailedTitle: 'We could not complete that action',
      notFoundTitle: 'Page not found',
      conflictTitle: 'This report has changed',
      unavailableTitle: 'Service temporarily unavailable',
      unexpectedTitle: 'Something needs our attention',
      reload: 'Reload',
      home: 'Return to the home page',
    },
  },
};

function routeWithKind(kind: string): ActivatedRoute {
  return {
    paramMap: of(convertToParamMap({ kind })),
    snapshot: { data: {}, paramMap: convertToParamMap({ kind }) },
  } as unknown as ActivatedRoute;
}

describe('SCR-17 error page (IMP-098)', () => {
  it('defines ten situations with PRD titles and details', () => {
    expect(ERROR_PAGE_KINDS).toHaveLength(10);
    for (const kind of ERROR_PAGE_KINDS) {
      const spec = errorPageSpec(kind);
      expect(spec.titleKey.startsWith('errors.page.')).toBe(true);
      expect(spec.detailKey.startsWith('errors.')).toBe(true);
    }
    expect(errorPageSpec('status-conflict').action).toBe('reload');
    expect(errorPageSpec('page-not-found').action).toBe('home');
    expect(errorPageSpec('wrong-role').titleKey).toBe('errors.page.wrongRoleTitle');
  });

  it('renders wrong-role title and detail', async () => {
    await TestBed.configureTestingModule({
      imports: [ErrorPageComponent],
      providers: [
        provideZonelessChangeDetection(),
        provideRouter([]),
        { provide: ActivatedRoute, useValue: routeWithKind('wrong-role') },
        ...provideTestTransloco(translations),
      ],
    }).compileComponents();
    seedTranslations(TestBed.inject(TranslocoService), translations);

    const fixture: ComponentFixture<ErrorPageComponent> =
      TestBed.createComponent(ErrorPageComponent);
    fixture.detectChanges();
    await fixture.whenStable();
    const text = (fixture.nativeElement as HTMLElement).textContent ?? '';
    expect(text).toContain('This page needs a different permission');
    expect(text).toContain('Use the workspace assigned to your account.');
  });

  it('defines only the approved actions: Reload on conflict, home on page not found', () => {
    for (const kind of ERROR_PAGE_KINDS) {
      const expected =
        kind === 'status-conflict' ? 'reload' : kind === 'page-not-found' ? 'home' : null;
      expect(errorPageSpec(kind).action, kind).toBe(expected);
    }
  });

  it('renders a labelled home link on page not found', async () => {
    await TestBed.resetTestingModule();
    await TestBed.configureTestingModule({
      imports: [ErrorPageComponent],
      providers: [
        provideZonelessChangeDetection(),
        provideRouter([]),
        { provide: ActivatedRoute, useValue: routeWithKind('page-not-found') },
        ...provideTestTransloco(translations),
      ],
    }).compileComponents();
    seedTranslations(TestBed.inject(TranslocoService), translations);

    const fixture = TestBed.createComponent(ErrorPageComponent);
    fixture.detectChanges();
    await fixture.whenStable();
    const anchor = (fixture.nativeElement as HTMLElement).querySelector('cp-text-link a')!;
    expect(anchor.getAttribute('href')).toBe('/');
    expect(anchor.textContent?.trim()).toBe('Return to the home page');
  });

  it('offers Reload for status conflict', async () => {
    await TestBed.resetTestingModule();
    await TestBed.configureTestingModule({
      imports: [ErrorPageComponent],
      providers: [
        provideZonelessChangeDetection(),
        provideRouter([]),
        { provide: ActivatedRoute, useValue: routeWithKind('status-conflict') },
        ...provideTestTransloco(translations),
      ],
    }).compileComponents();
    seedTranslations(TestBed.inject(TranslocoService), translations);

    const fixture = TestBed.createComponent(ErrorPageComponent);
    fixture.detectChanges();
    await fixture.whenStable();
    const text = (fixture.nativeElement as HTMLElement).textContent ?? '';
    expect(text).toContain('This report has changed');
    expect(text).toContain('Reload');
  });
});
