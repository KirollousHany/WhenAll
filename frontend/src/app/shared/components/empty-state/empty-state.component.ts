import { Component, input } from '@angular/core';
import { IconComponent, IconName } from '../icon/icon.component';

// Presentational component: clean empty state card reusable across all screens.
@Component({
  selector: 'app-empty-state',
  imports: [IconComponent],
  template: `
    <div class="wa-card p-4 p-md-5 text-center wa-enter">
      <div class="wa-empty-icon mx-auto mb-3">
        <app-icon [name]="icon()" [size]="24" />
      </div>
      <h2 class="h5 fw-bold mb-2">{{ title() }}</h2>
      <p class="text-secondary mb-0 mx-auto" style="max-width: 28rem;">{{ description() }}</p>
      <div class="mt-3">
        <ng-content />
      </div>
    </div>
  `,
  styles: `
    .wa-empty-icon {
      width: 3.5rem;
      height: 3.5rem;
      border-radius: 1rem;
      background-color: var(--color-primary-soft);
      color: var(--color-primary);
      display: inline-flex;
      align-items: center;
      justify-content: center;
    }
  `
})
export class EmptyStateComponent {
  readonly icon = input<IconName>('inbox');
  readonly title = input.required<string>();
  readonly description = input.required<string>();
}
