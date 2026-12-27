import { Component, computed, inject, input, output } from '@angular/core';
import { TranslationService } from '../../../core/i18n/translation.service';
import { IconComponent } from '../../../shared/components/icon/icon.component';
import { formatMinuteTime } from '../../host/host-room.models';
import { TimeRange } from '../public-room.models';
import { BLOCK_STEP_MINUTES, PointVisualState, RangeTapState } from './range-tap.state';

// Presentational (Dumb) component: renders one day's thumb-friendly 30-minute point-in-time buttons and chips.
@Component({
  selector: 'app-day-range-card',
  imports: [IconComponent],
  templateUrl: './day-range-card.component.html',
  styleUrl: './day-range-card.component.css'
})
export class DayRangeCardComponent {
  readonly i18n = inject(TranslationService);

  readonly dateIso = input.required<string>();
  readonly startHour = input.required<number>();
  readonly endHour = input.required<number>();
  readonly selectedMinutes = input.required<readonly number[]>();
  readonly disabled = input(false);
  readonly pendingAnchor = input<number | null>(null);

  readonly pointTapped = output<number>();
  readonly rangeRemoved = output<TimeRange>();
  readonly dayCleared = output<void>();

  readonly minMinute = computed(() => this.startHour() * 60);
  readonly maxMinute = computed(() => this.endHour() * 60);

  readonly pointMinutes = computed(() => {
    const list: number[] = [];
    for (let m = this.minMinute(); m <= this.maxMinute(); m += BLOCK_STEP_MINUTES) {
      list.push(m);
    }
    return list;
  });

  private readonly stateSnapshot = computed(() => {
    const s = new RangeTapState(this.minMinute(), this.maxMinute(), this.selectedMinutes());
    if (this.pendingAnchor() !== null) {
      s.tapPoint(this.pendingAnchor()!);
    }
    return s;
  });

  readonly ranges = computed(() => {
    const s = new RangeTapState(this.minMinute(), this.maxMinute(), this.selectedMinutes());
    return s.getRanges();
  });

  readonly dayTitle = computed(() => {
    const locale = this.i18n.lang() === 'ar' ? 'ar-EG' : 'en-US';
    const d = new Date(`${this.dateIso()}T12:00:00`);
    return new Intl.DateTimeFormat(locale, {
      weekday: 'long',
      month: 'short',
      day: 'numeric'
    }).format(d);
  });

  pointLabel(minute: number): string {
    return formatMinuteTime(minute, this.i18n.lang());
  }

  pointState(minute: number): PointVisualState {
    if (this.pendingAnchor() === minute) {
      return 'anchor';
    }
    return this.stateSnapshot().getPointState(minute);
  }

  rangeChipLabel(range: TimeRange): string {
    const totalMins = range.endMinute - range.startMinute;
    const hrs = Math.floor(totalMins / 60);
    const mins = totalMins % 60;

    let durationText: string;
    if (hrs === 0) {
      durationText = this.i18n.t('join.minutesOnly', { minutes: mins });
    } else if (mins === 0) {
      durationText =
        hrs === 1
          ? this.i18n.t('join.oneHour')
          : this.i18n.t('join.manyHours', { count: hrs });
    } else {
      const hourPart =
        hrs === 1
          ? this.i18n.t('join.oneHour')
          : this.i18n.t('join.manyHours', { count: hrs });
      durationText = this.i18n.t('join.hoursAndMinutes', { hours: hourPart, minutes: mins });
    }

    return this.i18n.t('join.freeRangeChip', {
      start: this.pointLabel(range.startMinute),
      end: this.pointLabel(range.endMinute),
      hours: durationText
    });
  }

  anchorHintText(): string {
    const anchor = this.pendingAnchor();
    if (anchor === null) return '';
    return this.i18n.t('join.anchorHint', { time: this.pointLabel(anchor) });
  }
}
