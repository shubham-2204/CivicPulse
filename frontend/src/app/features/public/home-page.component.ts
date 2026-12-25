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
import { inlineErrorContext } from '../../core/interceptors/problem.interceptor';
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
 * Home. In-page hashes target the services and how-it-works sections. "Report an issue" and the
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
  templateUrl: './home-page.component.html',
  styleUrl: './home-page.component.css',
})
export class HomePageComponent implements OnInit {
  private readonly api = inject(ApiClient);
  private readonly router = inject(Router);
  private readonly transloco = inject(TranslocoService);
  private readonly preferences = inject(PreferenceService);
  private readonly session = inject(SessionService);

  /** Visitors are sent to sign-in (same as the visitor navigation); citizens go to the report wizard. */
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
      this.stats.set(await firstValueFrom(this.api.getPublicStatistics(inlineErrorContext())));
    } catch {
      this.stats.set(null);
      this.statsError.set('home.statsFailed');
    } finally {
      this.statsLoading.set(false);
    }
  }

  private async loadCatalogue(): Promise<void> {
    this.catalogueError.set(null);
    try {
      const catalogue = await firstValueFrom(this.api.getCatalogue(inlineErrorContext()));
      this.departments.set(catalogue.departments.filter((item) => item.enabled));
      this.categories.set(catalogue.categories);
    } catch {
      this.categories.set([]);
      this.catalogueError.set('home.catalogueFailed');
    }
  }

  private async loadZones(): Promise<void> {
    this.zonesError.set(null);
    try {
      this.zones.set(await firstValueFrom(this.api.getZones(inlineErrorContext())));
    } catch {
      this.zones.set(null);
      this.zonesError.set('home.zonesFailed');
    }
  }
}
