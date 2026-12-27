import { Component, input, output } from '@angular/core';
import { IconComponent } from '../icon/icon.component';

// Presentational component: accessible confirmation modal with subtle fade/scale animation.
@Component({
  selector: 'app-confirm-modal',
  imports: [IconComponent],
  template: `
    @if (open()) {
      <div class="wa-backdrop" (click)="cancelled.emit()">
        <div
          class="wa-dialog wa-card p-4"
          role="dialog"
          aria-modal="true"
          [attr.aria-labelledby]="'wa-modal-title'"
          (click)="$event.stopPropagation()"
        >
          <div class="d-flex align-items-start gap-3 mb-3">
            <div class="wa-modal-icon" [class.wa-modal-icon-danger]="destructive()">
              <app-icon name="alert-circle" [size]="20" />
            </div>
            <div class="flex-grow-1">
              <h2 id="wa-modal-title" class="h5 fw-bold mb-1">{{ title() }}</h2>
              <p class="text-secondary small mb-0">{{ message() }}</p>
            </div>
            <button
              type="button"
              class="btn btn-sm border-0 text-muted p-1"
              aria-label="Close"
              [disabled]="busy()"
              (click)="cancelled.emit()"
            >
              <app-icon name="x" [size]="18" />
            </button>
          </div>
          <div class="d-flex flex-column-reverse flex-sm-row justify-content-end gap-2 mt-4">
            <button
              type="button"
              class="btn btn-outline-secondary"
              [disabled]="busy()"
              (click)="cancelled.emit()"
            >
              {{ cancelLabel() }}
            </button>
            <button
              type="button"
              class="btn d-inline-flex align-items-center justify-content-center gap-2"
              [class.btn-danger]="destructive()"
              [class.btn-primary]="!destructive()"
              [disabled]="busy()"
              (click)="confirmed.emit()"
            >
              @if (busy()) {
                <span class="spinner-border spinner-border-sm" aria-hidden="true"></span>
              }
              <span>{{ confirmLabel() }}</span>
            </button>
          </div>
        </div>
      </div>
    }
  `,
  styles: `
    .wa-backdrop {
      position: fixed;
      inset: 0;
      z-index: 1055;
      background-color: rgba(15, 23, 42, 0.45);
      backdrop-filter: blur(2px);
      display: flex;
      align-items: center;
      justify-content: center;
      padding: 1rem;
      animation: waFadeSlideUp 180ms ease both;
    }
    .wa-dialog {
      width: 100%;
      max-width: 26rem;
      animation: waScaleIn 220ms var(--ease-out-expo) both;
    }
    .wa-modal-icon {
      width: 2.5rem;
      height: 2.5rem;
      border-radius: 0.75rem;
      background-color: var(--color-primary-soft);
      color: var(--color-primary);
      display: inline-flex;
      align-items: center;
      justify-content: center;
      flex-shrink: 0;
    }
    .wa-modal-icon-danger {
      background-color: var(--color-danger-soft);
      color: var(--color-danger);
    }
  `
})
export class ConfirmModalComponent {
  readonly open = input.required<boolean>();
  readonly title = input.required<string>();
  readonly message = input.required<string>();
  readonly confirmLabel = input.required<string>();
  readonly cancelLabel = input('Cancel');
  readonly destructive = input(false);
  readonly busy = input(false);

  readonly confirmed = output<void>();
  readonly cancelled = output<void>();
}
