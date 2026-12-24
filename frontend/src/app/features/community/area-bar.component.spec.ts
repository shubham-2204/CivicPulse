import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { provideZonelessChangeDetection } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { PreferenceService } from '../../core/preferences/preference.service';
import { provideTestTransloco } from '../../../testing/transloco-testing';
import { AreaBarComponent } from './area-bar.component';

const i18n = {
  community: {
    area: {
      label: 'Area',
      current: 'Current area',
      home: 'Home area',
      change: 'Change area',
      zone: 'Zone',
      chooseZone: 'Choose a zone',
      locality: 'Locality search',
      radius: 'Radius',
      radiusValue: '{{km}} km',
      clear: 'Clear area',
      privacy: 'privacy',
      searchUnavailable: 'unavailable',
    },
  },
  map: { useDeviceLocation: 'Use my location' },
};

const zones = [
  {
    code: 'Z1',
    nameEn: 'Fixture Zone',
    nameHi: 'Fixture Zone',
    centre: { lat: 26.91, lon: 75.79 },
    localityCount: 2,
  },
];

describe('AreaBarComponent (IMP-156)', () => {
  beforeEach(() => {
    TestBed.configureTestingModule({
      imports: [AreaBarComponent],
      providers: [
        provideZonelessChangeDetection(),
        provideHttpClient(),
        provideHttpClientTesting(),
        provideTestTransloco(i18n),
        { provide: PreferenceService, useValue: { language: () => 'en' } },
      ],
    });
  });

  it('shows home area only when a saved area exists and hides clear when no area is set', () => {
    const fixture = TestBed.createComponent(AreaBarComponent);
    fixture.componentRef.setInput('areaLabel', 'Whole city');
    fixture.componentRef.setInput('hasSavedHome', false);
    fixture.componentRef.setInput('areaSet', false);
    fixture.componentRef.setInput('radiusKm', 5);
    fixture.componentRef.setInput('zones', zones);
    fixture.detectChanges();
    const root = fixture.nativeElement as HTMLElement;
    expect(root.textContent).toContain('Whole city');
    expect(root.textContent).not.toContain('Home area');
    expect(root.textContent).not.toContain('Clear area');
  });

  it('emits the invented fixture zone centre when a zone is chosen', () => {
    const fixture = TestBed.createComponent(AreaBarComponent);
    fixture.componentRef.setInput('areaLabel', 'Whole city');
    fixture.componentRef.setInput('hasSavedHome', true);
    fixture.componentRef.setInput('areaSet', true);
    fixture.componentRef.setInput('radiusKm', 5);
    fixture.componentRef.setInput('zones', zones);
    const picks: { lat: number; lon: number }[] = [];
    fixture.componentInstance.picked.subscribe((pick) => picks.push(pick));
    fixture.detectChanges();
    const select = fixture.nativeElement.querySelector('#area-zone') as HTMLSelectElement;
    select.value = 'Z1';
    select.dispatchEvent(new Event('change'));
    expect(picks).toEqual([{ lat: 26.91, lon: 75.79, label: 'Fixture Zone' }]);
    expect((fixture.nativeElement as HTMLElement).textContent).toContain('Home area');
    expect((fixture.nativeElement as HTMLElement).textContent).toContain('Clear area');
    TestBed.inject(HttpTestingController).verify();
  });

  it('changes radius by 5 on Page Down', () => {
    const fixture = TestBed.createComponent(AreaBarComponent);
    fixture.componentRef.setInput('areaLabel', 'Selected area · 5 km');
    fixture.componentRef.setInput('radiusKm', 10);
    fixture.detectChanges();
    const values: number[] = [];
    fixture.componentInstance.radiusChange.subscribe((value) => values.push(value));
    fixture.componentInstance.onRadiusKey({
      key: 'PageDown',
      preventDefault() {
        return;
      },
    } as KeyboardEvent);
    expect(values).toEqual([5]);
  });
});
