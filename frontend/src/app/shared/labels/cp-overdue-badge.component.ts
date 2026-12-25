import { ChangeDetectionStrategy, Component } from '@angular/core';
import { TranslocoPipe } from '@jsverse/transloco';
import { CpIconComponent } from '../icons/cp-icon.component';

/** Shown only when the parent includes it (server overdue flag; BR-SLA-07). */
@Component({
  selector: 'cp-overdue-badge',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [CpIconComponent, TranslocoPipe],
  templateUrl: './cp-overdue-badge.component.html',
  styleUrl: './cp-overdue-badge.component.css',
})
export class CpOverdueBadgeComponent {}
