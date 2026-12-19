import { ChangeDetectionStrategy, Component, computed, input, output } from '@angular/core';
import { RouterLink } from '@angular/router';
import { TranslocoPipe } from '@jsverse/transloco';
import type { CommunityCardView } from '../../core/contracts/community';
import { CpButtonComponent } from '../../shared/actions/cp-button.component';
import { CpCardComponent } from '../../shared/display/cp-card.component';
import { CpMessageBannerComponent } from '../../shared/feedback/cp-message-banner.component';
import { resolveCategoryIconName } from '../../shared/icons/category-icons';
import { CpIconComponent } from '../../shared/icons/cp-icon.component';
import {
  CpPriorityChipComponent,
  type ComplaintPriority,
} from '../../shared/labels/cp-priority-chip.component';
import {
  CpStatusChipComponent,
  type ComplaintStatus,
} from '../../shared/labels/cp-status-chip.component';
import { CpTagComponent } from '../../shared/labels/cp-tag.component';
import {
  CpProgressMeterComponent,
  type ProgressPercent,
} from '../../shared/lifecycle/cp-progress-meter.component';

/** C-50 community issue card (IMP-157). Never shows reporter identity. */
@Component({
  selector: 'cp-community-issue-card',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [
    RouterLink,
    TranslocoPipe,
    CpCardComponent,
    CpStatusChipComponent,
    CpPriorityChipComponent,
    CpProgressMeterComponent,
    CpTagComponent,
    CpButtonComponent,
    CpMessageBannerComponent,
    CpIconComponent,
  ],
  template: `
    <article
      class="cp-community-card"
      [class.cp-community-card--selected]="selected()"
      [attr.id]="'community-card-' + item().complaintId"
      [attr.data-selected]="selected() ? 'true' : null"
    >
      <cp-card>
        <p class="cp-community-card__ref">{{ item().reference }}</p>
        <h3 class="cp-community-card__title">
          <a [routerLink]="['/community/issues', item().complaintId]">{{ item().title }}</a>
        </h3>
        <p class="cp-community-card__meta">
          <span class="cp-community-card__icon" aria-hidden="true">
            <cp-icon [name]="categoryIcon()" size="sm" />
          </span>
          {{ 'catalogue.categories.' + item().category.code | transloco }}
          · {{ item().address }} · {{ zoneLabel() || item().zoneCode }}
        </p>
        <div class="cp-community-card__chips">
          <cp-status-chip [status]="asStatus(item().status)" />
          <cp-priority-chip [priority]="asPriority(item().priority)" />
          @if (showYours()) {
            <cp-tag labelKey="tags.yours" />
          }
        </div>
        <cp-progress-meter
          [percent]="asProgress(item().progressPercent)"
          [status]="asStatus(item().status)"
        />
        <dl class="cp-community-card__counts">
          <div>
            <dt>{{ 'community.card.reporters' | transloco }}</dt>
            <dd>{{ item().reporterCount }}</dd>
          </div>
          <div>
            <dt>{{ 'community.card.supporters' | transloco }}</dt>
            <dd>{{ item().supporterCount }}</dd>
          </div>
          @if (showDistance()) {
            <div>
              <dt>{{ 'community.card.distance' | transloco }}</dt>
              <dd>{{ 'community.card.metres' | transloco: { metres: item().distanceMeters } }}</dd>
            </div>
          }
        </dl>
        @if (showSupport()) {
          <div class="cp-community-card__support">
            @if (item().supportedByMe) {
              <cp-button
                variant="secondary"
                type="button"
                [disabled]="true"
                [ariaLabel]="
                  'community.support.supportedNamed' | transloco: { title: item().title }
                "
              >
                {{ 'community.support.supported' | transloco }}
              </cp-button>
            } @else {
              <cp-button
                variant="secondary"
                type="button"
                [busy]="supporting()"
                [ariaLabel]="'community.support.named' | transloco: { title: item().title }"
                (click)="support.emit()"
              >
                {{ 'community.support.action' | transloco }}
              </cp-button>
            }
          </div>
        }
        @if (supportErrorKey(); as err) {
          <cp-message-banner tone="error" [bodyKey]="err" />
        }
      </cp-card>
    </article>
  `,
  styles: `
    :host {
      display: block;
    }
    .cp-community-card--selected {
      border-radius: var(--cp-radius-md);
      outline: 2px solid var(--cp-color-primary);
      background: var(--cp-color-primary-subtle, var(--cp-color-bg-sunken));
    }
    .cp-community-card__ref {
      margin: 0;
      font-family: var(--cp-font-mono, ui-monospace, monospace);
      font-size: var(--cp-font-size-caption);
      color: var(--cp-color-text-muted);
    }
    .cp-community-card__title {
      margin: var(--cp-space-1) 0 0;
      font-size: var(--cp-font-size-h3);
    }
    .cp-community-card__title a {
      color: inherit;
    }
    .cp-community-card__meta,
    .cp-community-card__supported {
      margin: var(--cp-space-2) 0 0;
      color: var(--cp-color-text-secondary);
    }
    .cp-community-card__icon {
      display: inline-flex;
      vertical-align: -0.15em;
      margin-inline-end: var(--cp-space-1);
      color: var(--cp-color-primary);
    }
    .cp-community-card__chips,
    .cp-community-card__counts,
    .cp-community-card__support {
      display: flex;
      flex-wrap: wrap;
      gap: var(--cp-space-2);
      margin-top: var(--cp-space-3);
    }
    .cp-community-card__counts {
      margin-bottom: 0;
    }
    .cp-community-card__counts div {
      display: flex;
      gap: var(--cp-space-1);
    }
    .cp-community-card__counts dt {
      color: var(--cp-color-text-muted);
    }
    .cp-community-card__counts dd {
      margin: 0;
      font-weight: var(--cp-font-weight-semibold);
    }
  `,
})
export class CommunityIssueCardComponent {
  readonly item = input.required<CommunityCardView>();
  readonly zoneLabel = input('');
  readonly selected = input(false);
  readonly showYours = input(false);
  readonly showDistance = input(false);
  readonly showSupport = input(false);
  readonly supporting = input(false);
  readonly supportErrorKey = input<string | null>(null);
  readonly support = output<void>();

  readonly categoryIcon = computed(() => resolveCategoryIconName(this.item().category.code));

  readonly supportName = computed(() => this.item().title);

  asStatus(status: string): ComplaintStatus {
    return status as ComplaintStatus;
  }

  asPriority(priority: string): ComplaintPriority {
    return (priority === 'HIGH' || priority === 'MEDIUM' ? priority : 'LOW') as ComplaintPriority;
  }

  asProgress(value: number): ProgressPercent {
    return (
      value === 25 || value === 50 || value === 85 || value === 100 ? value : 0
    ) as ProgressPercent;
  }
}
