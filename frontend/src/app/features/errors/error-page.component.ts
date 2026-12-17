import { Component, computed, inject } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { ActivatedRoute } from '@angular/router';
import { TranslocoPipe } from '@jsverse/transloco';
import { map } from 'rxjs';

/**
 * SCR-17 stub (IMP-089). Full ten-kind catalogue is IMP-098.
 * Kind names follow the problem interceptor (PD-02 provisional).
 */
@Component({
  selector: 'cp-error-page',
  imports: [TranslocoPipe],
  template: `
    <h1>{{ titleKey() | transloco }}</h1>
    <p>{{ detailKey() | transloco }}</p>
  `,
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

  readonly titleKey = computed(() => {
    switch (this.kind()) {
      case 'wrong-role':
        return 'errors.ROLE_NOT_ALLOWED';
      case 'page-not-found':
        return 'errors.PAGE_NOT_FOUND';
      default:
        return 'errors.INTERNAL_ERROR';
    }
  });

  readonly detailKey = computed(() => {
    switch (this.kind()) {
      case 'wrong-role':
        return 'errors.page.wrongRoleDetail';
      case 'page-not-found':
        return 'errors.PAGE_NOT_FOUND';
      default:
        return 'errors.INTERNAL_ERROR';
    }
  });
}
