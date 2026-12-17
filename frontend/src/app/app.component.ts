import { Component, inject } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { RouterOutlet } from '@angular/router';
import { TranslocoService } from '@jsverse/transloco';

@Component({
  imports: [RouterOutlet],
  selector: 'app-root',
  styleUrl: './app.component.css',
  templateUrl: './app.component.html',
})
export class App {
  private readonly transloco = inject(TranslocoService);

  /** Brand from i18n (DO-09 stand-in). */
  protected readonly title = toSignal(this.transloco.selectTranslate('app.name'), {
    initialValue: 'CivicPulse',
  });
}
