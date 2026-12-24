import { Component, provideZonelessChangeDetection } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { TranslocoService } from '@jsverse/transloco';
import { provideTestTransloco, seedTranslations } from '../../../testing/transloco-testing';
import { CpButtonComponent } from './cp-button.component';
import { CpIconButtonComponent } from './cp-icon-button.component';
import { CpTextLinkComponent } from './cp-text-link.component';
import { CpSkipLinkComponent } from '../a11y/cp-skip-link.component';
import { CpIconComponent } from '../icons/cp-icon.component';
import { CP_ICON_NAMES } from '../icons/icon-registry';

@Component({
  imports: [CpTextLinkComponent],
  template: `
    <cp-text-link class="router" routerLink="/register">Register</cp-text-link>
    <cp-text-link class="native" href="/track">Track a complaint</cp-text-link>
  `,
})
class TextLinkHostComponent {}

const translations = {
  common: { sending: 'Sending…' },
  shell: { skipToContent: 'Skip to content' },
  a11y: { clear: 'Clear' },
};

describe('actions and icons (IMP-090)', () => {
  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [
        CpButtonComponent,
        CpIconButtonComponent,
        CpTextLinkComponent,
        CpSkipLinkComponent,
        CpIconComponent,
      ],
      providers: [
        provideZonelessChangeDetection(),
        provideRouter([]),
        ...provideTestTransloco(translations),
      ],
    }).compileComponents();
    seedTranslations(TestBed.inject(TranslocoService), translations);
  });

  it('renders a focusable button with focus-visible styles', () => {
    const fixture = TestBed.createComponent(CpButtonComponent);
    fixture.detectChanges();
    const button = (fixture.nativeElement as HTMLElement).querySelector('button');
    expect(button).toBeTruthy();
    expect(button!.disabled).toBe(false);
  });

  it('shows sending state when busy', () => {
    const fixture = TestBed.createComponent(CpButtonComponent);
    fixture.componentRef.setInput('busy', true);
    fixture.detectChanges();
    const button = (fixture.nativeElement as HTMLElement).querySelector('button')!;
    expect(button.getAttribute('aria-busy')).toBe('true');
    expect(button.disabled).toBe(true);
    expect(button.textContent).toContain('Sending');
  });

  it('exposes an accessible name on icon buttons', () => {
    const fixture = TestBed.createComponent(CpIconButtonComponent);
    fixture.componentRef.setInput('icon', 'clear');
    fixture.componentRef.setInput('labelKey', 'a11y.clear');
    fixture.detectChanges();
    const button = (fixture.nativeElement as HTMLElement).querySelector('button')!;
    expect(button.getAttribute('aria-label')).toBe('Clear');
  });

  it('renders a native text link', () => {
    const fixture = TestBed.createComponent(CpTextLinkComponent);
    fixture.componentRef.setInput('href', '/track');
    fixture.detectChanges();
    const anchor = (fixture.nativeElement as HTMLElement).querySelector('a')!;
    expect(anchor.getAttribute('href')).toBe('/track');
  });

  it('projects the label into both router and native text links', () => {
    const fixture = TestBed.createComponent(TextLinkHostComponent);
    fixture.detectChanges();
    const host = fixture.nativeElement as HTMLElement;
    const router = host.querySelector('cp-text-link.router a')!;
    const native = host.querySelector('cp-text-link.native a')!;
    expect(router.getAttribute('href')).toBe('/register');
    expect(router.textContent?.trim()).toBe('Register');
    expect(native.getAttribute('href')).toBe('/track');
    expect(native.textContent?.trim()).toBe('Track a complaint');
  });

  it('targets main content from the skip link', () => {
    const fixture = TestBed.createComponent(CpSkipLinkComponent);
    fixture.detectChanges();
    const link = (fixture.nativeElement as HTMLElement).querySelector('a')!;
    expect(link.getAttribute('href')).toBe('#main-content');
    expect(link.textContent).toContain('Skip to content');
  });

  it('focuses main content in place instead of following the href', () => {
    const main = document.createElement('main');
    main.id = 'main-content';
    main.tabIndex = -1;
    document.body.appendChild(main);
    try {
      const fixture = TestBed.createComponent(CpSkipLinkComponent);
      fixture.detectChanges();
      const link = (fixture.nativeElement as HTMLElement).querySelector('a')!;
      const click = new MouseEvent('click', { bubbles: true, cancelable: true });
      link.dispatchEvent(click);
      expect(click.defaultPrevented).toBe(true);
      expect(document.activeElement).toBe(main);
    } finally {
      main.remove();
    }
  });

  it('renders every registered icon without throwing', () => {
    for (const name of CP_ICON_NAMES) {
      const fixture = TestBed.createComponent(CpIconComponent);
      fixture.componentRef.setInput('name', name);
      expect(() => fixture.detectChanges()).not.toThrow();
      const svg = (fixture.nativeElement as HTMLElement).querySelector('svg');
      expect(svg?.getAttribute('aria-hidden')).toBe('true');
    }
  });
});
