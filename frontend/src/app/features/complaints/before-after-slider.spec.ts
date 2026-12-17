import { provideZonelessChangeDetection } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { provideTestTransloco } from '../../testing/transloco-testing';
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
    expect(root.querySelectorAll('img').length).toBe(2);
    expect(root.querySelector('input[type="range"]')).toBeTruthy();
  });
});
