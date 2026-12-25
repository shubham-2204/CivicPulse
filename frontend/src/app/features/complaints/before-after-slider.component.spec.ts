import { provideZonelessChangeDetection } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { provideTestTransloco } from '../../../testing/transloco-testing';
import { BeforeAfterSliderComponent } from './before-after-slider.component';

describe('BeforeAfterSliderComponent (IMP-127)', () => {
  beforeEach(() => {
    TestBed.configureTestingModule({
      imports: [BeforeAfterSliderComponent],
      providers: [
        provideZonelessChangeDetection(),
        provideTestTransloco({
          detail: {
            beforeAfter: 'Before and after',
            beforeAfterControl: 'Compare',
            beforeAfterValueText: 'Showing {{percent}}% before',
            before: 'Before',
            after: 'After',
          },
        }),
      ],
    });
  });

  it('renders both images and a range control', () => {
    const fixture = TestBed.createComponent(BeforeAfterSliderComponent);
    fixture.componentRef.setInput('beforeUrl', '/api/v1/complaints/1/evidence/1');
    fixture.componentRef.setInput('afterUrl', '/api/v1/complaints/1/evidence/2');
    fixture.detectChanges();
    const root = fixture.nativeElement as HTMLElement;
    const imgs = root.querySelectorAll('img');
    expect(imgs.length).toBe(2);
    expect(imgs[0]?.getAttribute('alt')).toBe('After');
    expect(imgs[1]?.getAttribute('alt')).toBe('Before');
    const range = root.querySelector('input[type="range"]');
    expect(range).toBeTruthy();
    expect(range?.getAttribute('aria-valuetext')).toBe('Showing 50% before');
  });
});
