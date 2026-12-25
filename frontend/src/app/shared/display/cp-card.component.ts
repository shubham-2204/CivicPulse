import { ChangeDetectionStrategy, Component, input } from '@angular/core';
import { RouterLink } from '@angular/router';
import { TranslocoPipe } from '@jsverse/transloco';

@Component({
  selector: 'cp-card',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [RouterLink, TranslocoPipe],
  templateUrl: './cp-card.component.html',
  styleUrl: './cp-card.component.css',
})
export class CpCardComponent {
  readonly variant = input<'plain' | 'interactive'>('plain');
  readonly selected = input(false);
  readonly headingKey = input<string | null>(null);
  readonly href = input<string | null>(null);
  readonly routerLink = input<string | unknown[] | null>(null);
}
