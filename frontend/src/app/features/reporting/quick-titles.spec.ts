import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { provideZonelessChangeDetection, signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { ActivatedRoute, convertToParamMap, provideRouter } from '@angular/router';
import { TranslocoService } from '@jsverse/transloco';
import en from '../../../assets/i18n/en.json';
import hi from '../../../assets/i18n/hi.json';
import { PreferenceService } from '../../core/preferences/preference.service';
import { SessionService } from '../../core/session/session.service';
import { provideTestTransloco, seedTranslations } from '../../../testing/transloco-testing';
import { ReportPageComponent } from './report-page.component';

describe('ReportPageComponent quick titles and Hindi validation (G-08, G-10)', () => {
  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [ReportPageComponent],
      providers: [
        provideZonelessChangeDetection(),
        provideHttpClient(),
        provideHttpClientTesting(),
        provideRouter([]),
        provideTestTransloco({ en, hi }),
        {
          provide: ActivatedRoute,
          useValue: {
            snapshot: { queryParamMap: convertToParamMap({}) },
          },
        },
        {
          provide: SessionService,
          useValue: {
            user: signal({ role: 'CITIZEN' }),
            limits: signal(null),
            maps: signal(null),
            city: signal({
              name: 'Jaipur',
              centre: { lat: 26.9124, lon: 75.7873 },
              defaultRadiusKm: 5,
            }),
          },
        },
        {
          provide: PreferenceService,
          useValue: { language: signal('en'), theme: signal('light') },
        },
      ],
    }).compileComponents();
  });

  function flushCatalogue(http: HttpTestingController): void {
    http.expectOne('/api/v1/catalogue').flush({
      departments: [
        { id: 1, code: 'ROADS', name: 'Roads', enabled: true },
        { id: 2, code: 'WATER_SERVICES', name: 'Water services', enabled: true },
      ],
      categories: [
        {
          id: 1,
          code: 'ROADS',
          name: 'Roads',
          departmentId: 1,
          targetHours: 72,
          iconCode: 'road',
        },
        {
          id: 4,
          code: 'WATER_SUPPLY',
          name: 'Water supply',
          departmentId: 2,
          targetHours: 24,
          iconCode: 'water',
        },
      ],
    });
  }

  it('populates the title from category-matched quick titles without bypassing required validation', async () => {
    const transloco = TestBed.inject(TranslocoService);
    seedTranslations(transloco, en, 'en');
    transloco.setTranslation(hi, 'hi');

    const fixture = TestBed.createComponent(ReportPageComponent);
    const http = TestBed.inject(HttpTestingController);
    fixture.detectChanges();
    flushCatalogue(http);
    await fixture.whenStable();
    fixture.detectChanges();

    fixture.componentInstance.selectCategory(1);
    fixture.componentInstance.next();
    fixture.detectChanges();
    expect(fixture.componentInstance.step()).toBe('details');

    const root = fixture.nativeElement as HTMLElement;
    const quickButtons = root.querySelectorAll<HTMLButtonElement>(
      '.cp-report__quick-titles-list button.cp-button',
    );
    expect(quickButtons.length).toBe(3);
    expect(quickButtons[0]!.textContent?.trim()).toBe('Deep pothole on main road');

    quickButtons[0]!.click();
    fixture.detectChanges();

    expect(fixture.componentInstance.detailsForm.controls.title.value).toBe(
      'Deep pothole on main road',
    );
    expect(fixture.componentInstance.step()).toBe('details');

    // Attempt to advance without description or photo: validation must still block.
    fixture.componentInstance.next();
    fixture.detectChanges();
    expect(fixture.componentInstance.step()).toBe('details');
    expect(root.textContent).toContain('Enter a description between 15 and 2,000 characters.');
    expect(root.textContent).toContain('Add a photograph before continuing.');

    http.verify();
  });

  it('renders Hindi quick-title suggestions and Hindi validation messages when switched to Hindi', async () => {
    const transloco = TestBed.inject(TranslocoService);
    seedTranslations(transloco, en, 'en');
    transloco.setTranslation(hi, 'hi');
    transloco.setActiveLang('hi');

    const fixture = TestBed.createComponent(ReportPageComponent);
    const http = TestBed.inject(HttpTestingController);
    fixture.detectChanges();
    flushCatalogue(http);
    await fixture.whenStable();
    fixture.detectChanges();

    const root = fixture.nativeElement as HTMLElement;
    // Try advancing step 1 without selecting a category: Hindi category error appears.
    fixture.componentInstance.next();
    fixture.detectChanges();
    expect(root.textContent).toContain(hi.report.errors.category);

    // Select WATER_SUPPLY and move to step 2.
    fixture.componentInstance.selectCategory(4);
    fixture.componentInstance.next();
    fixture.detectChanges();

    const quickButtons = root.querySelectorAll<HTMLButtonElement>(
      '.cp-report__quick-titles-list button.cp-button',
    );
    expect(quickButtons.length).toBe(3);
    expect(quickButtons[0]!.textContent?.trim()).toBe(hi.report.quickTitles.WATER_SUPPLY['0']);

    quickButtons[1]!.click();
    fixture.detectChanges();
    expect(fixture.componentInstance.detailsForm.controls.title.value).toBe(
      hi.report.quickTitles.WATER_SUPPLY['1'],
    );

    // Validation messages on missing description & photo render in Hindi.
    fixture.componentInstance.next();
    fixture.detectChanges();
    expect(root.textContent).toContain(hi.report.errors.description);
    expect(root.textContent).toContain(hi.report.errors.photo);

    http.verify();
  });
});
