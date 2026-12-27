import { Component, input } from '@angular/core';

// Presentational component: reusable skeleton placeholder block for loading states.
@Component({
  selector: 'app-skeleton',
  template: `
    <div
      class="wa-skeleton"
      [style.width]="width()"
      [style.height]="height()"
      [style.border-radius]="radius()"
      aria-hidden="true"
    ></div>
  `,
  styles: `
    :host {
      display: block;
    }
    .wa-skeleton {
      background-color: var(--bg-subtle);
      animation: waSkeletonPulse 1.4s ease-in-out infinite;
    }
  `
})
export class SkeletonComponent {
  readonly width = input('100%');
  readonly height = input('1rem');
  readonly radius = input('0.625rem');
}
