import { ChangeDetectionStrategy, Component, computed, inject } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { ActivatedRoute } from '@angular/router';
import { TranslocoPipe } from '@jsverse/transloco';
import { map } from 'rxjs';
import { CpButtonComponent } from '../../shared/actions/cp-button.component';
import { CpTextLinkComponent } from '../../shared/actions/cp-text-link.component';
import { CpIconComponent } from '../../shared/icons/cp-icon.component';
import { errorPageSpec } from './error-page-kinds';

/** SCR-17 — ten situations; 401 is never a page (IMP-098). */
@Component({
  selector: 'cp-error-page',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [TranslocoPipe, CpIconComponent, CpButtonComponent, CpTextLinkComponent],
  templateUrl: './error-page.component.html',
  styleUrl: './error-page.component.css',
})
export class ErrorPageComponent {
  private readonly route = inject(ActivatedRoute);

  private readonly kind = toSignal(
    this.route.paramMap.pipe(
      map(
        (params) =>
          params.get('kind') ??
          (this.route.snapshot.data['kind'] as string | undefined) ??
          'page-not-found',
      ),
    ),
    { initialValue: 'page-not-found' },
  );

  readonly spec = computed(() => errorPageSpec(this.kind()));

  reload(): void {
    globalThis.location.reload();
  }
}
