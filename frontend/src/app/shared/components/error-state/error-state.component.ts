import { Component, input, output } from '@angular/core';
import { IconComponent } from '../icon/icon.component';

// Presentational component: standardized inline error state with retry action.
@Component({
  selector: 'app-error-state',
  imports: [IconComponent],
  template: `
    <div class="wa-card p-4 p-md-5 text-center wa-enter" role="alert">
      <div class="wa-err-icon mx-auto mb-3">
        <app-icon name="alert-circle" [size]="24" />
      </div>
      <h2 class="h5 fw-bold mb-2">{{ title() }}</h2>
      <p class="text-secondary mb-3 mx-auto" style="max-width: 28rem;">{{ message() }}</p>
      @if (retryLabel()) {
        <button type="button" class="btn btn-outline-secondary" (click)="retry.emit()">
          {{ retryLabel() }}
        </button>
      }
    </div>
  `,
  styles: `
    .wa-err-icon {
      width: 3.5rem;
      height: 3.5rem;
      border-radius: 1rem;
      background-color: var(--color-danger-soft);
      color: var(--color-danger);
      display: inline-flex;
      align-items: center;
      justify-content: center;
    }
  `
})
export class ErrorStateComponent {
  readonly title = input.required<string>();
  readonly message = input.required<string>();
  readonly retryLabel = input<string | null>(null);
  readonly retry = output<void>();
}
