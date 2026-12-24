import { provideZonelessChangeDetection } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { TranslocoService } from '@jsverse/transloco';
import type { SimilarComplaintItem } from '../../core/contracts/complaints';
import { provideTestTransloco, seedTranslations } from '../../../testing/transloco-testing';
import { DuplicateSuggestionsComponent } from './duplicate-suggestions.component';

const en = {
  report: {
    duplicatesLabel: 'Similar nearby reports',
    duplicatesTitle: 'Similar nearby reports',
    distanceMeters: '{{meters}} m away',
    supporters: '{{count}} supporters',
    sameIssue: 'Same issue',
    linked: 'Linked',
    removeLink: 'Remove link',
  },
};
const hi = {
  report: { ...en.report, distanceMeters: '{{meters}} मी. दूर' },
};

function item(id: number, distanceMeters: number, canLink: boolean): SimilarComplaintItem {
  return {
    id,
    reference: `CP-2026-00000000000${id}`,
    title: `Nearby ${id}`,
    address: 'Market road',
    status: 'REPORTED',
    distanceMeters,
    supporterCount: 0,
    priority: 'LOW',
    canLink,
  };
}

describe('DuplicateSuggestionsComponent distance (DEF-07)', () => {
  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [DuplicateSuggestionsComponent],
      providers: [provideZonelessChangeDetection(), ...provideTestTransloco({ en, hi })],
    }).compileComponents();
  });

  function render(items: SimilarComplaintItem[], lang: 'en' | 'hi'): string[] {
    seedTranslations(TestBed.inject(TranslocoService), lang === 'en' ? en : hi, lang);
    const fixture = TestBed.createComponent(DuplicateSuggestionsComponent);
    fixture.componentRef.setInput('items', items);
    fixture.detectChanges();
    return [...(fixture.nativeElement as HTMLElement).querySelectorAll('.cp-dup__meta')].map(
      (meta) => meta.textContent ?? '',
    );
  }

  it('shows whole metres for fractional and boundary distances', () => {
    const metas = render(
      [
        item(1, 18.90313752964944, true),
        item(2, 149.5, true),
        item(3, 150, true),
        item(4, 193.47917236171335, false),
        item(5, 249.49, false),
      ],
      'en',
    );
    expect(metas.map((m) => /([\d.]+) m away/.exec(m)?.[1])).toEqual([
      '19',
      '150',
      '150',
      '193',
      '249',
    ]);
    expect(metas.join(' ')).not.toMatch(/\d\.\d/);
  });

  it('keeps the Same issue action tied to canLink, not to the rounded value', () => {
    seedTranslations(TestBed.inject(TranslocoService), en, 'en');
    const fixture = TestBed.createComponent(DuplicateSuggestionsComponent);
    fixture.componentRef.setInput('items', [item(1, 149.6, true), item(2, 150.4, false)]);
    fixture.detectChanges();
    const cards = [...(fixture.nativeElement as HTMLElement).querySelectorAll('.cp-dup__card')];
    expect(cards.map((c) => c.querySelector('button')?.textContent?.trim() ?? null)).toEqual([
      'Same issue',
      null,
    ]);
  });

  it('uses the Hindi unit with whole metres', () => {
    const [meta] = render([item(1, 193.47917236171335, false)], 'hi');
    expect(meta).toContain('193 मी. दूर');
  });
});
