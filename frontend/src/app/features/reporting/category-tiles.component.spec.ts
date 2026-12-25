import { provideZonelessChangeDetection } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import en from '../../../assets/i18n/en.json';
import hi from '../../../assets/i18n/hi.json';
import { CATEGORY_CODES } from '../../core/i18n/catalogue-codes';
import { provideTestTransloco } from '../../../testing/transloco-testing';
import { CATEGORY_CODE_TO_ICON_SLUG } from '../../shared/icons/category-icons';
import { CategoryTilesComponent } from './category-tiles.component';

describe('CategoryTilesComponent icons and keyboard navigation (G-09, C-52)', () => {
  it('renders SVG category icons and supports keyboard roving navigation', async () => {
    await TestBed.configureTestingModule({
      imports: [CategoryTilesComponent],
      providers: [provideZonelessChangeDetection(), ...provideTestTransloco({ en, hi })],
    }).compileComponents();

    const fixture = TestBed.createComponent(CategoryTilesComponent);
    const categories = CATEGORY_CODES.map((code, index) => ({
      id: index + 1,
      code,
      name: code,
      departmentId: 1,
      targetHours: 48,
      iconCode: CATEGORY_CODE_TO_ICON_SLUG[code],
    }));
    fixture.componentRef.setInput('categories', categories);
    fixture.componentRef.setInput('departments', [
      { id: 1, code: 'ROADS', name: 'Roads', enabled: true },
    ]);
    fixture.componentRef.setInput('selectedId', 1);
    fixture.detectChanges();

    const root = fixture.nativeElement as HTMLElement;
    const buttons = root.querySelectorAll<HTMLButtonElement>('button.cp-category-tile');
    expect(buttons.length).toBe(16);
    expect(buttons[0]!.getAttribute('tabindex')).toBe('0');
    expect(buttons[1]!.getAttribute('tabindex')).toBe('-1');

    for (const btn of buttons) {
      const iconSvg = btn.querySelector('.cp-category-tile__icon svg');
      expect(iconSvg).toBeTruthy();
      expect(iconSvg?.getAttribute('aria-hidden')).toBe('true');
      expect(btn.getAttribute('data-category-icon')).not.toBe('cat-other');
    }

    let selected: number | null = null;
    fixture.componentInstance.categorySelect.subscribe((id) => {
      selected = id;
    });

    buttons[0]!.dispatchEvent(new KeyboardEvent('keydown', { key: 'ArrowRight', bubbles: true }));
    expect(selected).toBe(2);
  });
});
