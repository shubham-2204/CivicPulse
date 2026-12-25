import { ChangeDetectionStrategy, Component, computed, input, output } from '@angular/core';
import { RouterLink } from '@angular/router';
import { TranslocoPipe } from '@jsverse/transloco';
import type { CommunityCardView } from '../../core/contracts/community';
import { CpButtonComponent } from '../../shared/actions/cp-button.component';
import { CpCardComponent } from '../../shared/display/cp-card.component';
import { CpMessageBannerComponent } from '../../shared/feedback/cp-message-banner.component';
import { resolveCategoryIconName } from '../../shared/icons/category-icons';
import { CpIconComponent } from '../../shared/icons/cp-icon.component';
import { CpPriorityChipComponent } from '../../shared/labels/cp-priority-chip.component';
import { CpStatusChipComponent } from '../../shared/labels/cp-status-chip.component';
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
  templateUrl: './community-issue-card.component.html',
  styleUrl: './community-issue-card.component.css',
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

  asProgress(value: number): ProgressPercent {
    return (
      value === 25 || value === 50 || value === 85 || value === 100 ? value : 0
    ) as ProgressPercent;
  }
}
