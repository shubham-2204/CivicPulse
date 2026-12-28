import { ChangeDetectionStrategy, Component, input } from '@angular/core';
import { NgTemplateOutlet } from '@angular/common';
import { RouterLink } from '@angular/router';

@Component({
  selector: 'cp-text-link',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [RouterLink, NgTemplateOutlet],
  templateUrl: './cp-text-link.component.html',
  styleUrl: './cp-text-link.component.css',
})
export class CpTextLinkComponent {
  readonly routerLink = input<string | unknown[] | null>(null);
  readonly href = input<string | null>(null);
  readonly external = input(false);
  readonly download = input<string | boolean | null>(null);
  readonly standalone = input(false);
}
