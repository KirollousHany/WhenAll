import { Component, inject } from '@angular/core';
import { ToastService } from '../../../core/ui/toast.service';
import { IconComponent } from '../icon/icon.component';

@Component({
  selector: 'app-toast-container',
  imports: [IconComponent],
  template: `
    <div class="wa-toast-stack" aria-live="polite" aria-atomic="true">
      @for (toast of toastService.toasts(); track toast.id) {
        <div
          class="wa-toast d-flex align-items-center gap-2"
          [class.wa-toast-success]="toast.tone === 'success'"
          [class.wa-toast-error]="toast.tone === 'error'"
          role="status"
        >
          <app-icon
            [name]="toast.tone === 'success' ? 'check-circle' : 'alert-circle'"
            [size]="18"
          />
          <span class="flex-grow-1 small fw-medium">{{ toast.message }}</span>
          <button
            type="button"
            class="wa-toast-close"
            aria-label="Dismiss"
            (click)="toastService.dismiss(toast.id)"
          >
            <app-icon name="x" [size]="15" />
          </button>
        </div>
      }
    </div>
  `,
  styles: `
    .wa-toast-stack {
      position: fixed;
      bottom: 1.25rem;
      inset-inline: 1rem;
      z-index: 1080;
      display: flex;
      flex-direction: column;
      align-items: center;
      gap: 0.5rem;
      pointer-events: none;
    }
    .wa-toast {
      pointer-events: auto;
      width: 100%;
      max-width: 26rem;
      padding: 0.75rem 1rem;
      border-radius: var(--radius-md);
      background-color: var(--text-primary);
      color: #ffffff;
      box-shadow: var(--shadow-md);
      animation: waFadeSlideUp 220ms var(--ease-out-expo) both;
    }
    .wa-toast-success {
      background-color: var(--color-accent-dark);
    }
    .wa-toast-error {
      background-color: var(--color-danger);
    }
    .wa-toast-close {
      background: transparent;
      border: 0;
      color: rgba(255, 255, 255, 0.8);
      padding: 0.25rem;
      display: inline-flex;
      border-radius: 0.375rem;
      transition: color 150ms ease;
    }
    .wa-toast-close:hover {
      color: #ffffff;
    }
  `
})
export class ToastContainerComponent {
  readonly toastService = inject(ToastService);
}
