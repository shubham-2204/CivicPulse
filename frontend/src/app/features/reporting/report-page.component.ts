import {
  ChangeDetectionStrategy,
  Component,
  OnInit,
  computed,
  inject,
  signal,
  viewChild,
} from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { ActivatedRoute, Router } from '@angular/router';
import { TranslocoPipe } from '@jsverse/transloco';
import { firstValueFrom } from 'rxjs';
import { ApiClient } from '../../core/api-client';
import type { CatalogueCategory, CatalogueDepartment } from '../../core/contracts/catalogue';
import type {
  SimilarComplaintItem,
  SubmissionAcknowledgement,
} from '../../core/contracts/complaints';
import { ApiProblemError } from '../../core/contracts/problem';
import { markProblemHandled } from '../../core/interceptors/problem.interceptor';
import { SessionService } from '../../core/session.service';
import { CpPageHeaderComponent } from '../../layout/cp-page-header.component';
import { CpButtonComponent } from '../../shared/actions/cp-button.component';
import { CpSwitchComponent } from '../../shared/forms/cp-choice.component';
import { CpFormFieldComponent } from '../../shared/forms/cp-form-field.component';
import { CpTextInputComponent } from '../../shared/forms/cp-text-input.component';
import { CpTextareaComponent } from '../../shared/forms/cp-textarea.component';
import { CpMessageBannerComponent } from '../../shared/feedback/cp-message-banner.component';
import { ImageUploaderComponent } from '../../shared/media/image-uploader.component';
import { MapPickerComponent } from '../../shared/map/map-picker.component';
import type { MapCoordinates } from '../../shared/map/map-types';
import { firstFieldMessage } from '../auth/auth-validators';
import { Af03WizardRules } from './af03-wizard-rules';
import { CategoryTilesComponent } from './category-tiles.component';
import { DuplicateSuggestionsComponent } from './duplicate-suggestions.component';
import { WizardStepperComponent, type WizardStepId } from './wizard-stepper.component';

/** SCR-05 Report an issue — four-step wizard (IMP-123/124). AF-03 provisional. */
@Component({
  selector: 'cp-report-page',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [
    ReactiveFormsModule,
    TranslocoPipe,
    CpPageHeaderComponent,
    CpFormFieldComponent,
    CpTextInputComponent,
    CpTextareaComponent,
    CpSwitchComponent,
    CpButtonComponent,
    CpMessageBannerComponent,
    WizardStepperComponent,
    CategoryTilesComponent,
    ImageUploaderComponent,
    MapPickerComponent,
    DuplicateSuggestionsComponent,
  ],
  template: `
    <section class="cp-report">
      <cp-page-header titleKey="report.title" descriptionKey="report.description" />
      <cp-wizard-stepper [currentIndex]="stepIndex()" [errorSteps]="errorSteps()" />

      @if (formErrorKey(); as err) {
        <cp-message-banner tone="error" [bodyKey]="err" />
      }

      @if (step() === 'service') {
        <cp-category-tiles
          [categories]="categories()"
          [departments]="departments()"
          [selectedId]="categoryId()"
          (categorySelect)="selectCategory($event)"
        />
        @if (stepAttempted() && !categoryId()) {
          <p class="cp-report__error" role="alert">{{ 'report.errors.category' | transloco }}</p>
        }
      }

      @if (step() === 'details') {
        <form class="cp-report__form" [formGroup]="detailsForm">
          <cp-form-field
            labelKey="report.fields.title"
            controlId="report-title"
            [required]="true"
            [counterText]="titleCounter()"
            [errorKey]="detailsClientError('title')"
            [errorText]="serverError('title')"
          >
            <cp-text-input
              controlId="report-title"
              formControlName="title"
              [invalid]="!!detailsClientError('title')"
            />
          </cp-form-field>
          <cp-form-field
            labelKey="report.fields.description"
            controlId="report-description"
            [required]="true"
            [counterText]="descriptionCounter()"
            [errorKey]="detailsClientError('description')"
            [errorText]="serverError('description')"
          >
            <cp-textarea
              controlId="report-description"
              formControlName="description"
              [maxLength]="limits.descriptionMaxLength"
              [invalid]="!!detailsClientError('description')"
            />
          </cp-form-field>
          <div>
            <h2 class="cp-report__subhead">{{ 'report.fields.photo' | transloco }}</h2>
            <cp-image-uploader (fileChange)="onPhoto($event)" />
            @if (stepAttempted() && !photo()) {
              <p class="cp-report__error" role="alert">{{ 'report.errors.photo' | transloco }}</p>
            }
          </div>
        </form>
      }

      @if (step() === 'location') {
        <form class="cp-report__form" [formGroup]="locationForm">
          <p class="cp-report__note">{{ 'report.geocodeNotice' | transloco }}</p>
          <cp-map-picker [initial]="pin()" (pinChange)="onPin($event)" />
          @if (Af03.duplicateSuggestionsPlacement === 'under-map-step-3') {
            <cp-duplicate-suggestions
              [items]="similar()"
              [linkedId]="linkedId()"
              (link)="linkedId.set($event)"
              (unlink)="linkedId.set(null)"
            />
          }
          <cp-form-field
            labelKey="report.fields.address"
            controlId="report-address"
            [required]="true"
            [errorKey]="locationClientError()"
            [errorText]="serverError('address')"
          >
            <cp-text-input controlId="report-address" formControlName="address" />
          </cp-form-field>
          @if (stepAttempted() && !pin()) {
            <p class="cp-report__error" role="alert">{{ 'report.errors.pin' | transloco }}</p>
          }
        </form>
      }

      @if (step() === 'privacy') {
        <div class="cp-report__form">
          <cp-switch
            controlId="report-anonymous"
            labelKey="report.fields.anonymous"
            [formControl]="privacyForm.controls.anonymous"
          />
          <p class="cp-report__note">{{ 'report.anonymousHelp' | transloco }}</p>
          <section class="cp-report__review">
            <h2>{{ 'report.reviewTitle' | transloco }}</h2>
            <ul>
              <li>{{ 'report.review.category' | transloco }}: {{ selectedCategoryLabel() }}</li>
              <li>{{ 'report.review.department' | transloco }}: {{ selectedDepartmentName() }}</li>
              <li>
                {{ 'report.review.photo' | transloco }}:
                {{ photo() ? ('common.yes' | transloco) : ('common.no' | transloco) }}
              </li>
              <li>
                {{ 'report.review.location' | transloco }}:
                {{ locationForm.controls.address.value || ('common.notAvailable' | transloco) }}
              </li>
              <li>
                {{
                  privacyForm.controls.anonymous.value
                    ? ('report.review.anonymous' | transloco)
                    : ('report.review.named' | transloco)
                }}
              </li>
            </ul>
          </section>
        </div>
      }

      <div class="cp-report__nav cp-actions-row">
        @if (stepIndex() > 0) {
          <cp-button variant="secondary" type="button" [disabled]="busy()" (click)="back()">
            {{ 'report.back' | transloco }}
          </cp-button>
        }
        @if (step() !== 'privacy') {
          <cp-button variant="primary" type="button" [disabled]="busy()" (click)="next()">
            {{ 'report.next' | transloco }}
          </cp-button>
        } @else {
          <cp-button
            variant="primary"
            type="button"
            [busy]="busy()"
            [disabled]="busy()"
            (click)="submit()"
          >
            {{ 'report.submit' | transloco }}
          </cp-button>
        }
      </div>
    </section>
  `,
  styles: `
    .cp-report {
      max-width: var(--cp-container-form);
      margin: 0 auto;
      display: flex;
      flex-direction: column;
      gap: var(--cp-space-5);
    }
    .cp-report__form {
      display: flex;
      flex-direction: column;
      gap: var(--cp-space-4);
    }
    .cp-report__subhead {
      margin: 0 0 var(--cp-space-2);
      font-size: var(--cp-font-size-h3);
    }
    .cp-report__note {
      margin: 0;
      color: var(--cp-color-text-muted);
      font-size: var(--cp-font-size-caption);
    }
    .cp-report__error {
      margin: 0;
      color: var(--cp-color-error-text);
    }
    .cp-report__review {
      padding: var(--cp-space-4);
      border: var(--cp-border-width-1) solid var(--cp-color-border-subtle);
      border-radius: var(--cp-radius-md);
      background: var(--cp-color-bg-sunken);
    }
    .cp-report__review h2 {
      margin: 0 0 var(--cp-space-3);
      font-size: var(--cp-font-size-h3);
    }
    .cp-report__review ul {
      margin: 0;
      padding-inline-start: 1.25rem;
    }
    .cp-report__nav {
      justify-content: flex-end;
    }
  `,
})
export class ReportPageComponent implements OnInit {
  readonly Af03 = Af03WizardRules;

  private readonly api = inject(ApiClient);
  private readonly fb = inject(FormBuilder);
  private readonly session = inject(SessionService);
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly uploader = viewChild(ImageUploaderComponent);

  readonly step = signal<WizardStepId>('service');
  readonly stepIndex = computed(() => {
    const order: WizardStepId[] = ['service', 'details', 'location', 'privacy'];
    return order.indexOf(this.step());
  });
  readonly stepAttempted = signal(false);
  readonly errorSteps = signal<WizardStepId[]>([]);
  readonly busy = signal(false);
  readonly formErrorKey = signal<string | null>(null);
  readonly categories = signal<CatalogueCategory[]>([]);
  readonly departments = signal<CatalogueDepartment[]>([]);
  readonly categoryId = signal<number | null>(null);
  readonly photo = signal<File | null>(null);
  readonly pin = signal<MapCoordinates | null>(null);
  readonly similar = signal<SimilarComplaintItem[]>([]);
  readonly linkedId = signal<number | null>(null);
  private readonly fieldErrors = signal<Record<string, string[]> | null>(null);

  readonly limits = {
    titleMinLength: this.session.limits()?.titleMinLength ?? 5,
    titleMaxLength: this.session.limits()?.titleMaxLength ?? 120,
    descriptionMinLength: this.session.limits()?.descriptionMinLength ?? 15,
    descriptionMaxLength: this.session.limits()?.descriptionMaxLength ?? 2000,
    addressMinLength: this.session.limits()?.addressMinLength ?? 5,
    addressMaxLength: this.session.limits()?.addressMaxLength ?? 250,
  };

  readonly detailsForm = this.fb.nonNullable.group({
    title: [
      '',
      [
        Validators.required,
        Validators.minLength(this.limits.titleMinLength),
        Validators.maxLength(this.limits.titleMaxLength),
      ],
    ],
    description: [
      '',
      [
        Validators.required,
        Validators.minLength(this.limits.descriptionMinLength),
        Validators.maxLength(this.limits.descriptionMaxLength),
      ],
    ],
  });

  readonly locationForm = this.fb.nonNullable.group({
    address: [
      '',
      [
        Validators.required,
        Validators.minLength(this.limits.addressMinLength),
        Validators.maxLength(this.limits.addressMaxLength),
      ],
    ],
  });

  readonly privacyForm = this.fb.nonNullable.group({
    anonymous: [false],
  });

  ngOnInit(): void {
    void this.loadCatalogue();
  }

  titleCounter(): string {
    const value = this.detailsForm.controls.title.value ?? '';
    return `${value.length}/${this.limits.titleMaxLength}`;
  }

  descriptionCounter(): string {
    const value = this.detailsForm.controls.description.value ?? '';
    return `${value.length}/${this.limits.descriptionMaxLength}`;
  }

  selectCategory(id: number): void {
    this.categoryId.set(id);
  }

  onPhoto(file: File | null): void {
    this.photo.set(file);
  }

  onPin(coords: MapCoordinates): void {
    this.pin.set(coords);
    void this.refreshSimilar();
  }

  selectedCategoryLabel(): string {
    const cat = this.categories().find((c) => c.id === this.categoryId());
    return cat?.code ?? '';
  }

  selectedDepartmentName(): string {
    const cat = this.categories().find((c) => c.id === this.categoryId());
    if (!cat) {
      return '';
    }
    return this.departments().find((d) => d.id === cat.departmentId)?.name ?? '';
  }

  detailsClientError(field: 'title' | 'description'): string | null {
    const control = this.detailsForm.controls[field];
    if (!this.stepAttempted() && !control.touched) {
      return null;
    }
    if (control.invalid) {
      return field === 'title' ? 'report.errors.title' : 'report.errors.description';
    }
    return null;
  }

  locationClientError(): string | null {
    const control = this.locationForm.controls.address;
    if (!this.stepAttempted() && !control.touched) {
      return null;
    }
    return control.invalid ? 'report.errors.address' : null;
  }

  serverError(field: string): string | null {
    return firstFieldMessage(this.fieldErrors() ?? undefined, field);
  }

  back(): void {
    const order: WizardStepId[] = ['service', 'details', 'location', 'privacy'];
    const index = this.stepIndex();
    if (index > 0) {
      this.stepAttempted.set(false);
      this.step.set(order[index - 1]!);
    }
  }

  next(): void {
    this.stepAttempted.set(true);
    if (!this.validateCurrentStep()) {
      return;
    }
    const order: WizardStepId[] = ['service', 'details', 'location', 'privacy'];
    const index = this.stepIndex();
    if (index < order.length - 1) {
      this.stepAttempted.set(false);
      this.step.set(order[index + 1]!);
      if (order[index + 1] === 'location') {
        void this.refreshSimilar();
      }
    }
  }

  async submit(): Promise<void> {
    this.stepAttempted.set(true);
    if (!this.validateAll() || this.busy()) {
      return;
    }
    this.busy.set(true);
    this.formErrorKey.set(null);
    this.fieldErrors.set(null);
    try {
      const form = new FormData();
      form.append('categoryId', String(this.categoryId()));
      form.append('title', this.detailsForm.controls.title.value.trim());
      form.append('description', this.detailsForm.controls.description.value.trim());
      form.append('address', this.locationForm.controls.address.value.trim());
      form.append('latitude', String(this.pin()!.lat));
      form.append('longitude', String(this.pin()!.lon));
      form.append('anonymous', String(this.privacyForm.controls.anonymous.value));
      if (this.linkedId()) {
        form.append('linkedComplaintId', String(this.linkedId()));
      }
      form.append('photo', this.photo()!, this.photo()!.name);

      const result = await firstValueFrom(this.api.submitComplaint(form));
      const acknowledgement: SubmissionAcknowledgement = {
        complaintId: result.id,
        reference: result.reference,
        departmentName: result.department.name,
        dueAt: result.dueAt,
      };
      await this.router.navigate(['/complaints', result.id], { state: { acknowledgement } });
    } catch (error) {
      markProblemHandled(error);
      this.uploader()?.resetPhoto();
      this.photo.set(null);
      if (error instanceof ApiProblemError) {
        this.fieldErrors.set(error.problem.errors ?? null);
        this.formErrorKey.set('report.errors.submit');
      } else {
        this.formErrorKey.set('report.errors.submit');
      }
    } finally {
      this.busy.set(false);
    }
  }

  private validateCurrentStep(): boolean {
    const errors: WizardStepId[] = [];
    switch (this.step()) {
      case 'service':
        if (!this.categoryId()) {
          errors.push('service');
        }
        break;
      case 'details':
        this.detailsForm.markAllAsTouched();
        if (this.detailsForm.invalid || !this.photo()) {
          errors.push('details');
        }
        break;
      case 'location':
        this.locationForm.markAllAsTouched();
        if (this.locationForm.invalid || !this.pin()) {
          errors.push('location');
        }
        break;
      default:
        break;
    }
    this.errorSteps.set(errors);
    return errors.length === 0;
  }

  private validateAll(): boolean {
    const errors: WizardStepId[] = [];
    if (!this.categoryId()) {
      errors.push('service');
    }
    this.detailsForm.markAllAsTouched();
    if (this.detailsForm.invalid || !this.photo()) {
      errors.push('details');
    }
    this.locationForm.markAllAsTouched();
    if (this.locationForm.invalid || !this.pin()) {
      errors.push('location');
    }
    this.errorSteps.set(errors);
    if (errors.length) {
      this.step.set(errors[0]!);
    }
    return errors.length === 0;
  }

  private async loadCatalogue(): Promise<void> {
    try {
      const catalogue = await firstValueFrom(this.api.getCatalogue());
      this.departments.set(catalogue.departments.filter((d) => d.enabled));
      this.categories.set(catalogue.categories);
      const code = this.route.snapshot.queryParamMap.get('category');
      if (code) {
        const match = catalogue.categories.find((c) => c.code === code);
        if (match) {
          this.categoryId.set(match.id);
          // AF-03 provisional: preselect only; do not skip service step.
          if (Af03WizardRules.skipServiceStepWhenCategoryQuery) {
            this.step.set('details');
          }
        }
      }
    } catch (error) {
      markProblemHandled(error);
      this.formErrorKey.set('report.errors.catalogue');
    }
  }

  private async refreshSimilar(): Promise<void> {
    const categoryId = this.categoryId();
    const pin = this.pin();
    if (!categoryId || !pin) {
      this.similar.set([]);
      return;
    }
    try {
      const result = await firstValueFrom(this.api.findSimilar(categoryId, pin.lat, pin.lon));
      this.similar.set(result.items);
      if (this.linkedId() && !result.items.some((i) => i.id === this.linkedId())) {
        this.linkedId.set(null);
      }
    } catch {
      this.similar.set([]);
    }
  }
}
