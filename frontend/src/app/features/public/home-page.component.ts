import {
  ChangeDetectionStrategy,
  Component,
  computed,
  inject,
  OnInit,
  signal,
} from '@angular/core';
import { NgTemplateOutlet } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { TranslocoPipe, TranslocoService } from '@jsverse/transloco';
import { firstValueFrom } from 'rxjs';
import { ApiClient } from '../../core/api/api-client';
import type { CatalogueCategory, CatalogueDepartment } from '../../core/contracts/catalogue';
import type { ZonesView } from '../../core/contracts/locations';
import type { PublicStatisticsView } from '../../core/contracts/public';
import { ApiProblemError } from '../../core/contracts/problem';
import { markProblemHandled } from '../../core/interceptors/problem.interceptor';
import { PreferenceService } from '../../core/preferences/preference.service';
import { SessionService } from '../../core/session/session.service';
import { CpButtonComponent } from '../../shared/actions/cp-button.component';
import { formatAverageHours } from '../../shared/display/average-hours';
import { CpKpiTileComponent } from '../../shared/display/cp-kpi-tile.component';
import { CpLoadingIndicatorComponent } from '../../shared/feedback/cp-loading-indicator.component';
import { CpMessageBannerComponent } from '../../shared/feedback/cp-message-banner.component';
import {
  resolveCategoryIconName,
  type CpCategoryIconName,
} from '../../shared/icons/category-icons';
import { CpIconComponent } from '../../shared/icons/cp-icon.component';

/**
 * SCR-01 Home (IMP-161). AF-06 in-page hashes. DO-03 / OD-3: "Report an issue" and the
 * catalogue report links are offered to visitors and citizens only; staff see the
 * catalogue as information. Nothing role-specific renders until the session is known.
 */
@Component({
  selector: 'cp-home-page',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [
    NgTemplateOutlet,
    FormsModule,
    RouterLink,
    TranslocoPipe,
    CpButtonComponent,
    CpKpiTileComponent,
    CpLoadingIndicatorComponent,
    CpMessageBannerComponent,
    CpIconComponent,
  ],
  template: `
    <div class="cp-home">
      <section class="cp-home__intro" aria-labelledby="home-heading">
        <div class="cp-home__intro-copy">
          <h1 id="home-heading" tabindex="-1">{{ 'home.title' | transloco }}</h1>
          <p>{{ 'home.intro' | transloco }}</p>
          <div class="cp-home__actions">
            @if (reportPath(); as path) {
              <a class="cp-home__cta cp-home__cta--primary" [routerLink]="path">{{
                'home.report' | transloco
              }}</a>
            }
            <a class="cp-home__cta" routerLink="/track">{{ 'home.track' | transloco }}</a>
          </div>
        </div>
        <form class="cp-home__track" (ngSubmit)="track()">
          <label class="cp-home__track-label" for="cp-home-track">{{
            'home.trackLabel' | transloco
          }}</label>
          <input
            id="cp-home-track"
            class="cp-home__track-input"
            name="reference"
            autocomplete="off"
            [ngModel]="trackReference()"
            (ngModelChange)="trackReference.set($event)"
          />
          <cp-button type="submit" variant="secondary">{{
            'home.trackAction' | transloco
          }}</cp-button>
        </form>
      </section>

      <section class="cp-home__figures" aria-labelledby="home-figures">
        <h2 id="home-figures">{{ 'home.figuresTitle' | transloco }}</h2>
        @if (statsLoading()) {
          <div class="cp-home__figures-loading">
            <cp-loading-indicator />
          </div>
        } @else if (statsError(); as err) {
          <cp-message-banner tone="error" [bodyKey]="err" />
        } @else if (stats(); as data) {
          <div class="cp-home__tiles">
            <cp-kpi-tile labelKey="home.tileTotal" [value]="data.total" />
            <cp-kpi-tile labelKey="home.tileAwaiting" [value]="data.awaitingReview" />
            <cp-kpi-tile labelKey="home.tileWorking" [value]="data.beingWorkedOn" />
            <cp-kpi-tile labelKey="home.tileResolved" [value]="data.resolved" />
            <cp-kpi-tile
              labelKey="home.tileResolvedPercent"
              [value]="percentLabel(data.resolvedPercent)"
            />
            <div class="cp-home__average">
              <cp-kpi-tile
                labelKey="home.tileAverage"
                [value]="averageLabel(data.averageHoursToClosure)"
                unitKey="home.hoursUnit"
              />
              @if (data.averageHoursToClosure === null) {
                <span class="cp-visually-hidden">{{ 'home.averageNoData' | transloco }}</span>
              }
            </div>
            <cp-kpi-tile labelKey="home.tileCategories" [value]="data.categoryCount" />
            <cp-kpi-tile labelKey="home.tileZones" [value]="data.zoneCount" />
          </div>
        }
      </section>

      <section id="services" class="cp-home__catalogue" aria-labelledby="home-services">
        <h2 id="home-services">{{ 'home.catalogueTitle' | transloco }}</h2>
        @if (catalogueError(); as err) {
          <cp-message-banner tone="error" [bodyKey]="err" />
        } @else {
          <div class="cp-home__category-grid">
            @for (category of categories(); track category.id) {
              @if (catalogueLinksReport()) {
                <a
                  class="cp-home__category"
                  [routerLink]="['/report']"
                  [queryParams]="{ category: category.code }"
                  [attr.aria-label]="categoryName(category)"
                  [attr.data-category-code]="category.code"
                  [attr.data-category-icon]="categoryIcon(category)"
                >
                  <ng-container
                    [ngTemplateOutlet]="categoryBody"
                    [ngTemplateOutletContext]="{ $implicit: category }"
                  />
                </a>
              } @else {
                <div
                  class="cp-home__category cp-home__category--info"
                  [attr.data-category-code]="category.code"
                  [attr.data-category-icon]="categoryIcon(category)"
                >
                  <ng-container
                    [ngTemplateOutlet]="categoryBody"
                    [ngTemplateOutletContext]="{ $implicit: category }"
                  />
                </div>
              }
            }
            <ng-template #categoryBody let-category>
              <span class="cp-home__category-icon" aria-hidden="true">
                <cp-icon [name]="categoryIcon(category)" size="xl" />
              </span>
              <span class="cp-home__category-name">{{ categoryLabel(category.code) }}</span>
              <span class="cp-home__category-dept">{{
                departmentLabel(category.departmentId)
              }}</span>
              <span class="cp-home__category-hours">{{
                'report.targetHours' | transloco: { hours: category.targetHours }
              }}</span>
            </ng-template>
          </div>
        }
      </section>

      <section id="how-it-works" class="cp-home__how" aria-labelledby="home-how">
        <h2 id="home-how">{{ 'home.howTitle' | transloco }}</h2>
        <ol class="cp-home__steps">
          <li>
            <span class="cp-home__step-n" aria-hidden="true">1</span>
            <h3>{{ 'home.howReport' | transloco }}</h3>
            <p>{{ 'home.howReportBody' | transloco }}</p>
          </li>
          <li>
            <span class="cp-home__step-n" aria-hidden="true">2</span>
            <h3>{{ 'home.howAssign' | transloco }}</h3>
            <p>{{ 'home.howAssignBody' | transloco }}</p>
          </li>
          <li>
            <span class="cp-home__step-n" aria-hidden="true">3</span>
            <h3>{{ 'home.howRepair' | transloco }}</h3>
            <p>{{ 'home.howRepairBody' | transloco }}</p>
          </li>
          <li>
            <span class="cp-home__step-n" aria-hidden="true">4</span>
            <h3>{{ 'home.howVerify' | transloco }}</h3>
            <p>{{ 'home.howVerifyBody' | transloco }}</p>
          </li>
        </ol>
      </section>

      <section class="cp-home__anon" aria-labelledby="home-anon">
        <h2 id="home-anon">{{ 'home.anonTitle' | transloco }}</h2>
        <p>{{ 'home.anonBody' | transloco }}</p>
      </section>

      <section class="cp-home__zones" aria-labelledby="home-zones">
        <h2 id="home-zones">{{ 'home.zonesTitle' | transloco }}</h2>
        @if (zonesError(); as err) {
          <cp-message-banner tone="error" [bodyKey]="err" />
        } @else {
          <ul class="cp-home__zone-list">
            @for (name of zoneNames(); track name) {
              <li>
                <span class="cp-home__zone-tag">{{ name }}</span>
              </li>
            }
          </ul>
        }
      </section>
    </div>
  `,
  styles: `
    .cp-home {
      max-width: var(--cp-container-standard);
      margin: 0 auto;
      display: flex;
      flex-direction: column;
      gap: var(--cp-space-8, 2.5rem);
    }
    .cp-home h1 {
      margin: 0;
      font-size: var(--cp-font-size-h1);
    }
    .cp-home h2 {
      margin: 0 0 var(--cp-space-3);
      font-size: var(--cp-font-size-h2, 1.25rem);
    }
    .cp-home__intro {
      display: grid;
      gap: var(--cp-space-5);
    }
    .cp-home__intro-copy p {
      max-width: 45rem;
    }
    .cp-home__actions {
      display: flex;
      flex-wrap: wrap;
      gap: var(--cp-space-3);
    }
    .cp-home__cta {
      display: inline-flex;
      align-items: center;
      justify-content: center;
      min-height: var(--cp-touch-target);
      padding: 0 var(--cp-space-4);
      border-radius: var(--cp-radius-md);
      border: var(--cp-border-width-1) solid var(--cp-color-border-control);
      color: inherit;
      text-decoration: none;
      font-weight: var(--cp-font-weight-semibold);
    }
    .cp-home__cta--primary {
      background: var(--cp-color-primary);
      border-color: var(--cp-color-primary);
      color: var(--cp-color-text-on-primary);
    }
    .cp-home__track {
      padding: var(--cp-space-4);
      border: var(--cp-border-width-1) solid var(--cp-color-border-subtle);
      border-radius: var(--cp-radius-md);
      background: var(--cp-color-bg-surface);
      display: flex;
      flex-direction: column;
      gap: var(--cp-space-2);
    }
    .cp-home__track-label {
      font-weight: var(--cp-font-weight-semibold);
    }
    .cp-home__track-input {
      min-height: var(--cp-touch-target);
      padding: 0 var(--cp-space-3);
      border: var(--cp-border-width-1) solid var(--cp-color-border-control);
      border-radius: var(--cp-radius-md);
      font-family: var(--cp-font-mono, ui-monospace, monospace);
      font-size: inherit;
    }
    .cp-home__tiles,
    .cp-home__category-grid {
      display: grid;
      grid-template-columns: repeat(2, minmax(0, 1fr));
      gap: var(--cp-space-3);
    }
    .cp-home__figures-loading {
      min-height: 8rem;
    }
    .cp-home__average {
      position: relative;
    }
    .cp-visually-hidden {
      position: absolute;
      width: 1px;
      height: 1px;
      padding: 0;
      margin: -1px;
      overflow: hidden;
      clip: rect(0, 0, 0, 0);
      white-space: nowrap;
    }
    .cp-home__category {
      display: flex;
      flex-direction: column;
      gap: var(--cp-space-1h, 0.375rem);
      min-height: var(--cp-touch-target);
      min-width: 0;
      padding: var(--cp-space-4);
      border: var(--cp-border-width-1) solid var(--cp-color-border-subtle);
      border-radius: var(--cp-radius-md);
      background: var(--cp-color-bg-surface);
      color: inherit;
      text-decoration: none;
      overflow-wrap: anywhere;
    }
    a.cp-home__category:hover {
      border-color: var(--cp-color-border-control);
      background: var(--cp-color-bg-row-hover);
    }
    .cp-home__category:focus-visible,
    .cp-home__cta:focus-visible,
    .cp-home__track-input:focus-visible {
      outline: var(--cp-border-width-focus) solid var(--cp-color-focus-ring);
      outline-offset: var(--cp-focus-offset);
    }
    .cp-home__category-icon {
      display: inline-flex;
      color: var(--cp-color-primary);
      line-height: 0;
      margin-bottom: var(--cp-space-1);
    }
    .cp-home__category-name {
      font-weight: var(--cp-font-weight-semibold);
    }
    .cp-home__category-dept,
    .cp-home__category-hours {
      font-size: var(--cp-font-size-caption);
      color: var(--cp-color-text-secondary);
    }
    .cp-home__steps {
      list-style: none;
      margin: 0;
      padding: 0;
      display: grid;
      gap: var(--cp-space-4);
    }
    .cp-home__steps li {
      display: grid;
      gap: var(--cp-space-1);
    }
    .cp-home__step-n {
      display: inline-flex;
      align-items: center;
      justify-content: center;
      width: 2rem;
      height: 2rem;
      border-radius: 50%;
      background: var(--cp-color-primary-subtle, var(--cp-color-bg-sunken));
      font-weight: var(--cp-font-weight-semibold);
    }
    .cp-home__steps h3,
    .cp-home__steps p,
    .cp-home__anon p {
      margin: 0;
    }
    .cp-home__anon {
      padding: var(--cp-space-4);
      border: var(--cp-border-width-1) solid var(--cp-color-border-subtle);
      border-radius: var(--cp-radius-md);
      background: var(--cp-color-bg-surface);
    }
    .cp-home__zone-list {
      list-style: none;
      margin: 0;
      padding: 0;
      display: flex;
      flex-wrap: wrap;
      gap: var(--cp-space-2);
    }
    .cp-home__zone-tag {
      display: inline-flex;
      align-items: center;
      min-height: var(--cp-chip-height, 1.75rem);
      padding: 0 var(--cp-space-2);
      border-radius: var(--cp-radius-pill);
      border: var(--cp-border-width-1) solid var(--cp-color-border-subtle);
      background: var(--cp-color-secondary-subtle);
      color: var(--cp-color-secondary);
      font-size: var(--cp-font-size-label);
      font-weight: var(--cp-font-weight-semibold);
    }
    @media (min-width: 56rem) {
      .cp-home__intro {
        grid-template-columns: 7fr 5fr;
        align-items: start;
      }
      .cp-home__tiles,
      .cp-home__category-grid {
        grid-template-columns: repeat(4, minmax(0, 1fr));
      }
    }
    @media (min-width: 40rem) {
      .cp-home__steps {
        grid-template-columns: repeat(4, minmax(0, 1fr));
      }
      .cp-home__track {
        flex-direction: row;
        align-items: center;
        flex-wrap: wrap;
      }
      .cp-home__track-input {
        flex: 1 1 10rem;
      }
    }
    @media (max-width: 39.99rem) {
      .cp-home__actions {
        flex-direction: column;
      }
      .cp-home__cta {
        width: 100%;
      }
    }
  `,
})
export class HomePageComponent implements OnInit {
  private readonly api = inject(ApiClient);
  private readonly router = inject(Router);
  private readonly transloco = inject(TranslocoService);
  private readonly preferences = inject(PreferenceService);
  private readonly session = inject(SessionService);

  /** Visitors are sent to sign-in (same as the visitor navigation); citizens go to SCR-05. */
  readonly reportPath = computed((): string | null => {
    if (!this.session.resolved()) {
      return null;
    }
    if (!this.session.authenticated()) {
      return '/sign-in';
    }
    return this.session.user()?.role === 'CITIZEN' ? '/report' : null;
  });

  readonly catalogueLinksReport = computed(() => this.reportPath() !== null);

  readonly trackReference = signal('');
  readonly statsLoading = signal(true);
  readonly statsError = signal<string | null>(null);
  readonly catalogueError = signal<string | null>(null);
  readonly zonesError = signal<string | null>(null);
  readonly stats = signal<PublicStatisticsView | null>(null);
  readonly categories = signal<CatalogueCategory[]>([]);
  readonly departments = signal<CatalogueDepartment[]>([]);
  readonly zones = signal<ZonesView | null>(null);

  readonly zoneNames = computed(() => {
    const view = this.zones();
    if (!view) {
      return [];
    }
    const hindi = this.preferences.language() === 'hi';
    const names = view.zones.map((zone) => (hindi ? zone.nameHi : zone.nameEn));
    names.push(hindi ? view.other.nameHi : view.other.nameEn);
    return names;
  });

  ngOnInit(): void {
    void this.load();
  }

  track(): void {
    const reference = this.trackReference().trim();
    if (!reference) {
      void this.router.navigateByUrl('/track');
      return;
    }
    void this.router.navigate(['/track', reference]);
  }

  percentLabel(value: number): string {
    return `${value}%`;
  }

  averageLabel(value: number | null | undefined): string {
    return formatAverageHours(value);
  }

  categoryLabel(code: string): string {
    return this.transloco.translate(`catalogue.categories.${code}`);
  }

  departmentLabel(departmentId: number): string {
    const department = this.departments().find((item) => item.id === departmentId);
    if (!department) {
      return '';
    }
    return this.transloco.translate(`catalogue.departments.${department.code}`);
  }

  categoryName(category: CatalogueCategory): string {
    return `${this.categoryLabel(category.code)}, ${this.departmentLabel(category.departmentId)}`;
  }

  categoryIcon(category: Pick<CatalogueCategory, 'code' | 'iconCode'>): CpCategoryIconName {
    return resolveCategoryIconName(category);
  }

  private async load(): Promise<void> {
    await Promise.all([this.loadStats(), this.loadCatalogue(), this.loadZones()]);
  }

  private async loadStats(): Promise<void> {
    this.statsLoading.set(true);
    this.statsError.set(null);
    try {
      this.stats.set(await firstValueFrom(this.api.getPublicStatistics()));
    } catch (error) {
      if (error instanceof ApiProblemError) {
        markProblemHandled(error);
      }
      this.stats.set(null);
      this.statsError.set('home.statsFailed');
    } finally {
      this.statsLoading.set(false);
    }
  }

  private async loadCatalogue(): Promise<void> {
    this.catalogueError.set(null);
    try {
      const catalogue = await firstValueFrom(this.api.getCatalogue());
      this.departments.set(catalogue.departments.filter((item) => item.enabled));
      this.categories.set(catalogue.categories);
    } catch (error) {
      if (error instanceof ApiProblemError) {
        markProblemHandled(error);
      }
      this.categories.set([]);
      this.catalogueError.set('home.catalogueFailed');
    }
  }

  private async loadZones(): Promise<void> {
    this.zonesError.set(null);
    try {
      this.zones.set(await firstValueFrom(this.api.getZones()));
    } catch (error) {
      if (error instanceof ApiProblemError) {
        markProblemHandled(error);
      }
      this.zones.set(null);
      this.zonesError.set('home.zonesFailed');
    }
  }
}
