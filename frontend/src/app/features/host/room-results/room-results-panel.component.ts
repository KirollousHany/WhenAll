import { Component, computed, effect, inject, input, output, signal } from '@angular/core';
import { TranslationService } from '../../../core/i18n/translation.service';
import { EmptyStateComponent } from '../../../shared/components/empty-state/empty-state.component';
import { ErrorStateComponent } from '../../../shared/components/error-state/error-state.component';
import { IconComponent } from '../../../shared/components/icon/icon.component';
import { SkeletonComponent } from '../../../shared/components/skeleton/skeleton.component';
import { MatchedWindow, RoomDetail, RoomResults, formatMinuteRange } from '../host-room.models';

interface ExtraGroup {
  count: number;
  windows: MatchedWindow[];
}

// Presentational (Dumb) component: renders the results gate, overlap windows, and progressive step-down reveal.
@Component({
  selector: 'app-room-results-panel',
  imports: [IconComponent, SkeletonComponent, EmptyStateComponent, ErrorStateComponent],
  templateUrl: './room-results-panel.component.html',
  styleUrl: './room-results-panel.component.css'
})
export class RoomResultsPanelComponent {
  readonly i18n = inject(TranslationService);

  readonly room = input.required<RoomDetail>();
  readonly results = input<RoomResults | null>(null);
  readonly isLoadingResults = input(false);
  readonly isRevealing = input(false);
  readonly errorMessage = input<string | null>(null);

  readonly revealRequested = output<boolean>(); // true = early reveal confirmation needed
  readonly retryRequested = output<void>();

  private readonly revealedCounts = signal<number[]>([]);

  readonly remainingCount = computed(() =>
    Math.max(0, this.room().expectedParticipants - this.room().submittedCount)
  );

  // Distinct partial group sizes >= halfThreshold sorted highest -> lowest (e.g. [3, 2] for a 4-person room).
  readonly availableLowerCounts = computed(() => {
    const res = this.results();
    if (!res?.additionalPartialWindows?.length) {
      return [];
    }
    const set = new Set<number>(res.additionalPartialWindows.map((w) => w.freeCount));
    return [...set].sort((a, b) => b - a);
  });

  readonly nextLowerCount = computed(() => {
    const revealed = this.revealedCounts();
    return this.availableLowerCounts().find((c) => !revealed.includes(c)) ?? null;
  });

  readonly visibleExtraGroups = computed<ExtraGroup[]>(() => {
    const res = this.results();
    const revealed = this.revealedCounts();
    if (!res?.additionalPartialWindows?.length || revealed.length === 0) {
      return [];
    }
    return [...revealed]
      .sort((a, b) => b - a)
      .map((count) => ({
        count,
        windows: res.additionalPartialWindows.filter((w) => w.freeCount === count)
      }))
      .filter((g) => g.windows.length > 0);
  });

  readonly hasReachedHalf = computed(
    () => this.revealedCounts().length > 0 && this.nextLowerCount() === null
  );

  constructor() {
    // Reset progressive step-down whenever a fresh results payload loads.
    effect(() => {
      this.results();
      this.revealedCounts.set([]);
    });
  }

  revealNextGroup(): void {
    const next = this.nextLowerCount();
    if (next === null) return;
    this.revealedCounts.update((list) => [...list, next]);
  }

  formatDay(dateIso: string): string {
    const locale = this.i18n.lang() === 'ar' ? 'ar-EG' : 'en-US';
    const d = new Date(`${dateIso}T12:00:00`);
    return new Intl.DateTimeFormat(locale, {
      weekday: 'short',
      month: 'short',
      day: 'numeric'
    }).format(d);
  }

  formatWindow(w: MatchedWindow): string {
    return formatMinuteRange(w.startMinute, w.endMinute, this.i18n.lang());
  }

  durationLabel(totalMinutes: number): string {
    const hrs = Math.floor(totalMinutes / 60);
    const mins = totalMinutes % 60;
    if (hrs === 0) {
      return this.i18n.t('join.minutesOnly', { minutes: mins });
    }
    if (mins === 0) {
      return hrs === 1
        ? this.i18n.t('join.oneHour')
        : this.i18n.t('join.manyHours', { count: hrs });
    }
    const hourPart =
      hrs === 1
        ? this.i18n.t('join.oneHour')
        : this.i18n.t('join.manyHours', { count: hrs });
    return this.i18n.t('join.hoursAndMinutes', { hours: hourPart, minutes: mins });
  }
}
