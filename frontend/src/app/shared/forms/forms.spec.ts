import { provideZonelessChangeDetection, Component } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { FormControl, ReactiveFormsModule } from '@angular/forms';
import { TranslocoService } from '@jsverse/transloco';
import { provideTestTransloco, seedTranslations } from '../../../testing/transloco-testing';
import { CpFormFieldComponent } from './cp-form-field.component';
import { CpTextInputComponent } from './cp-text-input.component';
import { CpTextareaComponent } from './cp-textarea.component';
import { CpErrorSummaryComponent } from './cp-error-summary.component';
import { utf16Length } from './utf16-length';

const translations = {
  forms: {
    title: 'Title',
    required: '(required)',
  },
  errors: {
    REQUIRED: 'This field is required.',
    VALIDATION_FAILED: 'Check the highlighted fields.',
    TOO_SHORT: 'Enter at least the minimum number of characters.',
  },
};

@Component({
  imports: [CpFormFieldComponent, CpTextInputComponent, ReactiveFormsModule],
  template: `
    <cp-form-field
      labelKey="forms.title"
      controlId="title"
      [required]="true"
      errorKey="errors.REQUIRED"
    >
      <cp-text-input controlId="title" [formControl]="control" [invalid]="true" />
    </cp-form-field>
  `,
})
class FormFieldHost {
  readonly control = new FormControl('', { nonNullable: true });
}

describe('form components (IMP-091)', () => {
  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [FormFieldHost, CpTextareaComponent, CpErrorSummaryComponent],
      providers: [provideZonelessChangeDetection(), ...provideTestTransloco(translations)],
    }).compileComponents();
    seedTranslations(TestBed.inject(TranslocoService), translations);
  });

  it('wires label, required cue and field error', () => {
    const fixture = TestBed.createComponent(FormFieldHost);
    fixture.detectChanges();
    const host = fixture.nativeElement as HTMLElement;
    expect(host.querySelector('label')?.getAttribute('for')).toBe('title');
    expect(host.textContent).toContain('(required)');
    expect(host.textContent).toContain('This field is required.');
    expect(host.querySelector('input')?.getAttribute('aria-invalid')).toBe('true');
  });

  it('counts UTF-16 code units for the textarea counter', () => {
    expect(utf16Length('hi')).toBe(2);
    expect(utf16Length('🙂')).toBe(2);
    const fixture = TestBed.createComponent(CpTextareaComponent);
    fixture.componentRef.setInput('controlId', 'desc');
    fixture.componentRef.setInput('maxLength', 10);
    fixture.componentInstance.writeValue('🙂a');
    expect(fixture.componentInstance.counterText()).toBe('3 / 10');
  });

  it('focuses the error summary and moves focus to a field link', () => {
    const field = document.createElement('input');
    field.id = 'title';
    document.body.appendChild(field);

    const fixture = TestBed.createComponent(CpErrorSummaryComponent);
    fixture.componentRef.setInput('items', [{ id: 'title', messageKey: 'errors.REQUIRED' }]);
    fixture.detectChanges();

    const summary = (fixture.nativeElement as HTMLElement).querySelector(
      '.cp-error-summary',
    ) as HTMLElement;
    expect(document.activeElement).toBe(summary);

    const link = summary.querySelector('a') as HTMLAnchorElement;
    link.click();
    expect(document.activeElement).toBe(field);
    field.remove();
  });

  it('maps server field codes through translations', () => {
    const transloco = TestBed.inject(TranslocoService);
    expect(transloco.translate('errors.TOO_SHORT')).toBe(
      'Enter at least the minimum number of characters.',
    );
  });
});
