import { Component } from '@angular/core';
import { RouterOutlet } from '@angular/router';
import { CpSkipLinkComponent } from './shared/a11y/cp-skip-link.component';

@Component({
  imports: [RouterOutlet, CpSkipLinkComponent],
  selector: 'app-root',
  styleUrl: './app.component.css',
  templateUrl: './app.component.html',
})
export class App {}
