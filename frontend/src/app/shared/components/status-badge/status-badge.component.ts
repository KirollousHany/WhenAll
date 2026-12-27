import { Component, inject, input } from '@angular/core';
import { TranslationService } from '../../../core/i18n/translation.service';
import { RoomStatus } from '../../../features/host/host-room.models';

@Component({
  selector: 'app-status-badge',
  template: `
    <span
      class="wa-status-badge"
      [class.wa-status-collecting]="status() === 'Collecting'"
      [class.wa-status-ready]="status() === 'Ready'"
      [class.wa-status-revealed]="status() === 'Revealed'"
    >
      <span class="wa-status-dot" aria-hidden="true"></span>
      <span>{{ label() }}</span>
    </span>
  `,
  styles: `
    .wa-status-badge {
      display: inline-flex;
      align-items: center;
      gap: 0.4rem;
      padding: 0.25rem 0.65rem;
      border-radius: 999px;
      font-size: 0.75rem;
      font-weight: 700;
      white-space: nowrap;
      animation: waValuePop 220ms var(--ease-out-expo);
    }
    .wa-status-dot {
      width: 0.45rem;
      height: 0.45rem;
      border-radius: 999px;
      background-color: currentColor;
    }
    .wa-status-collecting {
      background-color: var(--color-warning-soft);
      color: var(--color-warning);
    }
    .wa-status-ready {
      background-color: var(--color-accent-soft);
      color: var(--color-accent-dark);
    }
    .wa-status-revealed {
      background-color: var(--color-primary-soft);
      color: var(--color-primary);
    }
  `
})
export class StatusBadgeComponent {
  private readonly i18n = inject(TranslationService);
  readonly status = input.required<RoomStatus>();

  protected label(): string {
    switch (this.status()) {
      case 'Ready':
        return this.i18n.t('status.ready');
      case 'Revealed':
        return this.i18n.t('status.revealed');
      default:
        return this.i18n.t('status.collecting');
    }
  }
}
