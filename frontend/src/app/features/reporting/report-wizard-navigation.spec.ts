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
import { ImageUploaderComponent } from '../../shared/media/cp-image-uploader.component';
import { provideTestTransloco, seedTranslations } from '../../../testing/transloco-testing';
import { ReportPageComponent } from './report-page.component';

const catalogue = {
  departments: [{ id: 1, code: 'ROADS', name: 'Roads', enabled: true }],
  categories: [
    { id: 1, code: 'ROADS', name: 'Roads', departmentId: 1, targetHours: 72, iconCode: 'road' },
    {
      id: 2,
      code: 'STREETLIGHTS',
      name: 'Streetlights',
      departmentId: 1,
      targetHours: 48,
      iconCode: 'light',
    },
  ],
};

function configure(query: Record<string, string>): void {
  TestBed.configureTestingModule({
    imports: [ReportPageComponent],
    providers: [
      provideZonelessChangeDetection(),
      provideHttpClient(),
      provideHttpClientTesting(),
      provideRouter([]),
      provideTestTransloco({ en, hi }),
      {
        provide: ActivatedRoute,
        useValue: { snapshot: { queryParamMap: convertToParamMap(query) } },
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
  });
  const transloco = TestBed.inject(TranslocoService);
  seedTranslations(transloco, en, 'en');
  transloco.setTranslation(hi, 'hi');
}

async function render(lang: 'en' | 'hi' = 'en') {
  TestBed.inject(TranslocoService).setActiveLang(lang);
  const fixture = TestBed.createComponent(ReportPageComponent);
  const http = TestBed.inject(HttpTestingController);
  fixture.detectChanges();
  http.expectOne('/api/v1/catalogue').flush(catalogue);
  await fixture.whenStable();
  fixture.detectChanges();
  return { fixture, http, root: fixture.nativeElement as HTMLElement };
}

function photo(): File {
  return new File([new Uint8Array([1, 2, 3])], 'pothole.jpg', { type: 'image/jpeg' });
}

async function settleFocus(): Promise<void> {
  await new Promise((resolve) => setTimeout(resolve, 0));
}

describe('ReportPageComponent wizard navigation (G-03, AF-03 / OD-4)', () => {
  it('preselects ?category= without skipping Step 1', async () => {
    configure({ category: 'STREETLIGHTS' });
    const { fixture, root, http } = await render();
    const page = fixture.componentInstance;
    expect(page.categoryId()).toBe(2);
    expect(page.step()).toBe('service');
    const checked = root.querySelector('[role="radio"][aria-checked="true"]');
    expect(checked?.getAttribute('data-category-code')).toBe('STREETLIGHTS');
    http.verify();
  });

  it('ignores an unknown ?category= code and still starts on Step 1', async () => {
    configure({ category: 'NOT_A_CATEGORY' });
    const { fixture, http } = await render();
    expect(fixture.componentInstance.categoryId()).toBeNull();
    expect(fixture.componentInstance.step()).toBe('service');
    http.verify();
  });

  it('moves in order with Next/Back, keeps entered state, and has no step links', async () => {
    configure({});
    const { fixture, root, http } = await render();
    const page = fixture.componentInstance;

    expect(root.querySelector('cp-wizard-stepper a')).toBeNull();
    expect(root.textContent).not.toContain(en.report.back);

    page.selectCategory(1);
    page.next();
    fixture.detectChanges();
    expect(page.step()).toBe('details');

    page.detailsForm.controls.title.setValue('Broken road surface');
    page.detailsForm.controls.description.setValue('Large broken patch near the bus stop.');
    const file = photo();
    page.onPhoto(file);
    page.next();
    fixture.detectChanges();
    expect(page.step()).toBe('location');

    page.back();
    fixture.detectChanges();
    expect(page.step()).toBe('details');
    expect(page.detailsForm.controls.title.value).toBe('Broken road surface');
    expect(page.detailsForm.controls.description.value).toBe(
      'Large broken patch near the bus stop.',
    );
    expect(page.photo()).toBe(file);
    const uploader = fixture.debugElement.query(
      (el) => el.componentInstance instanceof ImageUploaderComponent,
    ).componentInstance as ImageUploaderComponent;
    expect(uploader.file()).toBe(file);

    page.back();
    fixture.detectChanges();
    expect(page.step()).toBe('service');
    expect(page.categoryId()).toBe(1);
    expect(page.stepIndex()).toBe(0);
    http.match(() => true);
  });

  it('blocks Next on missing required fields and focuses the field to fix', async () => {
    configure({});
    const { fixture, root, http } = await render();
    const page = fixture.componentInstance;

    page.next();
    fixture.detectChanges();
    await settleFocus();
    expect(page.step()).toBe('service');
    expect(page.errorSteps()).toEqual(['service']);
    expect(document.activeElement?.id).toBe('report-error-category');
    expect(root.textContent).toContain(en.report.errors.category);

    page.selectCategory(1);
    page.next();
    fixture.detectChanges();

    page.next();
    fixture.detectChanges();
    await settleFocus();
    expect(page.step()).toBe('details');
    expect(page.firstInvalidTargetId()).toBe('report-title');
    expect(document.activeElement?.id).toBe('report-title');
    expect(root.textContent).toContain(en.report.errors.title);

    page.detailsForm.controls.title.setValue('Broken road surface');
    page.detailsForm.controls.description.setValue('Large broken patch near the bus stop.');
    page.next();
    fixture.detectChanges();
    await settleFocus();
    expect(page.step()).toBe('details');
    expect(document.activeElement?.id).toBe('report-error-photo');
    http.verify();
  });

  it('places duplicate suggestions under the map on Step 3 only', async () => {
    configure({});
    const { fixture, root, http } = await render();
    const page = fixture.componentInstance;
    expect(root.querySelector('cp-duplicate-suggestions')).toBeNull();

    page.selectCategory(1);
    page.next();
    page.detailsForm.controls.title.setValue('Broken road surface');
    page.detailsForm.controls.description.setValue('Large broken patch near the bus stop.');
    page.onPhoto(photo());
    page.next();
    fixture.detectChanges();
    expect(page.step()).toBe('location');

    const map = root.querySelector('cp-map-picker');
    const duplicates = root.querySelector('cp-duplicate-suggestions');
    const address = root.querySelector('#report-address');
    expect(map).toBeTruthy();
    expect(duplicates).toBeTruthy();
    expect(map!.compareDocumentPosition(duplicates!) & Node.DOCUMENT_POSITION_FOLLOWING).toBe(
      Node.DOCUMENT_POSITION_FOLLOWING,
    );
    expect(duplicates!.compareDocumentPosition(address!) & Node.DOCUMENT_POSITION_FOLLOWING).toBe(
      Node.DOCUMENT_POSITION_FOLLOWING,
    );

    page.next();
    fixture.detectChanges();
    await settleFocus();
    expect(page.step()).toBe('location');
    expect(document.activeElement?.id).toBe('report-error-pin');
    http.match(() => true);
  });

  it('renders the wizard controls and errors in Hindi', async () => {
    configure({});
    const { fixture, root, http } = await render('hi');
    const page = fixture.componentInstance;
    expect(root.textContent).toContain(hi.report.next);

    page.next();
    fixture.detectChanges();
    expect(root.textContent).toContain(hi.report.errors.category);

    page.selectCategory(1);
    page.next();
    fixture.detectChanges();
    expect(root.textContent).toContain(hi.report.back);
    expect(root.textContent).toContain(hi.report.next);
    http.verify();
  });
});
