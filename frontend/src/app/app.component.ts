import { Component, inject, OnInit } from '@angular/core';
import { FocusOnNavigate } from './core/a11y/focus-on-navigate';
import { ShellComponent } from './layout/shell.component';
import { CpSkipLinkComponent } from './shared/a11y/cp-skip-link.component';

@Component({
  imports: [CpSkipLinkComponent, ShellComponent],
  selector: 'app-root',
  styleUrl: './app.component.css',
  templateUrl: './app.component.html',
})
export class App implements OnInit {
  private readonly focusOnNavigate = inject(FocusOnNavigate);

  ngOnInit(): void {
    this.focusOnNavigate.start();
  }
}
