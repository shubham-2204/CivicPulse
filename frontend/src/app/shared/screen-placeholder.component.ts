import { Component, inject } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { ActivatedRoute } from '@angular/router';
import { map } from 'rxjs';

/** Temporary screen stub until the screen IMP lands. */
@Component({
  selector: 'cp-screen-placeholder',
  template: `<h1>{{ title() }}</h1>`,
})
export class ScreenPlaceholderComponent {
  private readonly route = inject(ActivatedRoute);

  readonly title = toSignal(
    this.route.data.pipe(map((data) => String(data['title'] ?? 'CivicPulse'))),
    { initialValue: 'CivicPulse' },
  );
}
