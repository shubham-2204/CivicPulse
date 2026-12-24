import { provideZonelessChangeDetection } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { TranslocoService } from '@jsverse/transloco';
import { provideTestTransloco, seedTranslations } from '../../../testing/transloco-testing';
import { CpDialogComponent } from './cp-dialog.component';
import { CpEmptyStateComponent } from './cp-empty-state.component';
import { CpLoadingIndicatorComponent } from './cp-loading-indicator.component';
import { CpMessageBannerComponent } from './cp-message-banner.component';

const translations = {
  common: { loading: 'Loading…', sending: 'Sending…' },
  dialogs: {
    deleteTitle: 'Delete this report?',
    deleteBody: 'You can restore it later from Deleted reports.',
    confirm: 'Delete report',
    cancel: 'Cancel',
  },
  empty: { none: 'Nothing to show yet.' },
  banner: { error: 'Something went wrong.' },
};

describe('feedback components (IMP-094)', () => {
  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [
        CpDialogComponent,
        CpMessageBannerComponent,
        CpEmptyStateComponent,
        CpLoadingIndicatorComponent,
      ],
      providers: [provideZonelessChangeDetection(), ...provideTestTransloco(translations)],
    }).compileComponents();
    seedTranslations(TestBed.inject(TranslocoService), translations);
  });

  it('uses alertdialog role and cancels on Escape', () => {
    const opener = document.createElement('button');
    document.body.appendChild(opener);
    opener.focus();

    const fixture = TestBed.createComponent(CpDialogComponent);
    fixture.componentRef.setInput('open', true);
    fixture.componentRef.setInput('titleKey', 'dialogs.deleteTitle');
    fixture.componentRef.setInput('bodyKey', 'dialogs.deleteBody');
    fixture.componentRef.setInput('destructive', true);
    let cancelled = false;
    fixture.componentInstance.cancelled.subscribe(() => (cancelled = true));
    fixture.detectChanges();

    const dialog = (fixture.nativeElement as HTMLElement).querySelector('.cp-dialog')!;
    expect(dialog.getAttribute('role')).toBe('alertdialog');
    dialog.dispatchEvent(new KeyboardEvent('keydown', { key: 'Escape', bubbles: true }));
    expect(cancelled).toBe(true);
    opener.remove();
  });

  it('emits confirmed without closing so a busy caller can keep the dialog open', () => {
    const fixture = TestBed.createComponent(CpDialogComponent);
    fixture.componentRef.setInput('open', true);
    fixture.componentRef.setInput('titleKey', 'dialogs.deleteTitle');
    fixture.componentRef.setInput('bodyKey', 'dialogs.deleteBody');
    let confirmed = false;
    const openChanges: boolean[] = [];
    fixture.componentInstance.confirmed.subscribe(() => (confirmed = true));
    fixture.componentInstance.openChange.subscribe((open) => openChanges.push(open));
    fixture.detectChanges();

    const buttons = (fixture.nativeElement as HTMLElement).querySelectorAll('button');
    buttons[1]!.click();
    fixture.componentRef.setInput('confirmBusy', true);
    fixture.detectChanges();

    expect(confirmed).toBe(true);
    expect(openChanges).toEqual([]);
    expect((fixture.nativeElement as HTMLElement).querySelector('.cp-dialog')).toBeTruthy();
  });

  it('gives each open dialog unique title and body ids', () => {
    const first = TestBed.createComponent(CpDialogComponent);
    first.componentRef.setInput('open', true);
    first.componentRef.setInput('titleKey', 'dialogs.deleteTitle');
    first.componentRef.setInput('bodyKey', 'dialogs.deleteBody');
    first.detectChanges();

    const second = TestBed.createComponent(CpDialogComponent);
    second.componentRef.setInput('open', true);
    second.componentRef.setInput('titleKey', 'dialogs.deleteTitle');
    second.componentRef.setInput('bodyKey', 'dialogs.deleteBody');
    second.detectChanges();

    const firstRoot = first.nativeElement as HTMLElement;
    const secondRoot = second.nativeElement as HTMLElement;
    const firstTitle = firstRoot.querySelector('.cp-dialog__title')?.id;
    const secondTitle = secondRoot.querySelector('.cp-dialog__title')?.id;
    const firstBody = firstRoot.querySelector('.cp-dialog__body')?.id;
    const secondBody = secondRoot.querySelector('.cp-dialog__body')?.id;

    expect(firstTitle).toBeTruthy();
    expect(secondTitle).toBeTruthy();
    expect(firstTitle).not.toBe(secondTitle);
    expect(firstBody).not.toBe(secondBody);
    expect(firstRoot.querySelector('.cp-dialog')?.getAttribute('aria-labelledby')).toBe(firstTitle);
    expect(secondRoot.querySelector('.cp-dialog')?.getAttribute('aria-labelledby')).toBe(
      secondTitle,
    );
  });

  it('assigns alert role to error banners and status to success', () => {
    const error = TestBed.createComponent(CpMessageBannerComponent);
    error.componentRef.setInput('tone', 'error');
    error.componentRef.setInput('bodyKey', 'banner.error');
    error.detectChanges();
    expect((error.nativeElement as HTMLElement).querySelector('[role="alert"]')).toBeTruthy();

    const success = TestBed.createComponent(CpMessageBannerComponent);
    success.componentRef.setInput('tone', 'success');
    success.componentRef.setInput('bodyKey', 'banner.error');
    success.detectChanges();
    expect((success.nativeElement as HTMLElement).querySelector('[role="status"]')).toBeTruthy();
  });

  it('renders empty and loading copy', () => {
    const empty = TestBed.createComponent(CpEmptyStateComponent);
    empty.componentRef.setInput('messageKey', 'empty.none');
    empty.detectChanges();
    expect((empty.nativeElement as HTMLElement).textContent).toContain('Nothing to show yet.');

    const loading = TestBed.createComponent(CpLoadingIndicatorComponent);
    loading.detectChanges();
    const status = (loading.nativeElement as HTMLElement).querySelector('[role="status"]');
    expect(status?.textContent).toContain('Loading');
  });

  it('does not ship breadcrumbs, toast or skeleton components', async () => {
    const { readdirSync, statSync } = await import('node:fs');
    const { join } = await import('node:path');

    const walk = (dir: string): string[] => {
      const entries = readdirSync(dir);
      const files: string[] = [];
      for (const entry of entries) {
        const full = join(dir, entry);
        if (statSync(full).isDirectory()) {
          files.push(...walk(full));
        } else {
          files.push(full.toLowerCase());
        }
      }
      return files;
    };

    const files = walk(join(process.cwd(), 'src/app/shared'));
    expect(files.some((path) => path.includes('breadcrumb'))).toBe(false);
    expect(files.some((path) => path.includes('toast'))).toBe(false);
    expect(files.some((path) => path.includes('skeleton'))).toBe(false);
  });
});
