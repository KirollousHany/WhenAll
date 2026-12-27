import { Component, input } from '@angular/core';
import { IconComponent } from '../icon/icon.component';

@Component({
  selector: 'app-timezone-pill',
  imports: [IconComponent],
  template: `
    <span class="wa-tz-pill" [attr.title]="timeZoneId()">
      <app-icon name="globe" [size]="13" />
      <span>{{ timeZoneId() }}</span>
    </span>
  `,
  styles: `
    .wa-tz-pill {
      display: inline-flex;
      align-items: center;
      gap: 0.35rem;
      padding: 0.25rem 0.65rem;
      border-radius: 999px;
      background-color: var(--bg-subtle);
      color: var(--text-secondary);
      font-size: 0.75rem;
      font-weight: 600;
      border: 1px solid var(--border-color);
    }
  `
})
export class TimezonePillComponent {
  readonly timeZoneId = input.required<string>();
}
