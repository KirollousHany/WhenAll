import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { TranslationService } from '../../../core/i18n/translation.service';
import { ResolvedApiError } from '../../../core/ui/api-error.util';
import { ToastService } from '../../../core/ui/toast.service';
import { ErrorStateComponent } from '../../../shared/components/error-state/error-state.component';
import { IconComponent } from '../../../shared/components/icon/icon.component';
import { SkeletonComponent } from '../../../shared/components/skeleton/skeleton.component';
import { TimezonePillComponent } from '../../../shared/components/timezone-pill/timezone-pill.component';
import { TimeRange } from '../../participant/public-room.models';
import { DayRangeCardComponent } from '../../participant/range-tap-selector/day-range-card.component';
import { RangeTapState } from '../../participant/range-tap-selector/range-tap.state';
import { HostRoomFacade } from '../host-room.facade';
import { HostHourBlock } from '../host-room.models';

// Container component: authenticated host enters/edits their own availability directly (no "Who are you?" picker).
@Component({
  selector: 'app-host-availability',
  imports: [
    RouterLink,
    DayRangeCardComponent,
    ErrorStateComponent,
    SkeletonComponent,
    TimezonePillComponent,
    IconComponent
  ],
  templateUrl: './host-availability.component.html',
  styleUrl: './host-availability.component.css'
})
export class HostAvailabilityComponent implements OnInit {
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly toast = inject(ToastService);
  readonly facade = inject(HostRoomFacade);
  readonly i18n = inject(TranslationService);

  private roomId = 0;
  private dayStates = new Map<string, RangeTapState>();

  readonly isBusyAllDays = signal(false);
  readonly validationError = signal<string | null>(null);
  readonly dayBlocksMap = signal<Record<string, number[]>>({});
  readonly dayAnchorMap = signal<Record<string, number | null>>({});

  readonly data = this.facade.hostAvailability;
  readonly room = computed(() => this.data()?.room ?? null);

  readonly errorMessage = computed(() => {
    const err = this.facade.error();
    if (!err) return null;
    return err.key ? this.i18n.t(err.key) : (err.fallbackText ?? this.i18n.t('common.genericError'));
  });

  ngOnInit(): void {
    this.roomId = Number(this.route.snapshot.paramMap.get('id'));
    this.reload();
  }

  reload(): void {
    if (this.roomId <= 0) return;
    this.validationError.set(null);
    this.facade.loadHostAvailability(this.roomId, (loaded) => {
      this.initializeDayStates(
        loaded.room.days,
        loaded.room.dailyStartHour,
        loaded.room.dailyEndHour,
        loaded.blocks
      );
      this.isBusyAllDays.set(loaded.hasSubmitted && loaded.blocks.length === 0);
    });
  }

  onPointTapped(dateIso: string, pointHour: number): void {
    if (this.isBusyAllDays()) return;
    const state = this.dayStates.get(dateIso);
    if (!state) return;

    for (const [key, other] of this.dayStates.entries()) {
      if (key !== dateIso && other.pendingAnchor !== null) {
        other.tapPoint(other.pendingAnchor);
      }
    }

    state.tapPoint(pointHour);
    this.validationError.set(null);
    this.syncSnapshots();
  }

  onRangeRemoved(dateIso: string, range: TimeRange): void {
    const state = this.dayStates.get(dateIso);
    if (!state) return;
    state.removeRange(range);
    this.syncSnapshots();
  }

  onDayCleared(dateIso: string): void {
    const state = this.dayStates.get(dateIso);
    if (!state) return;
    state.clearAll();
    this.syncSnapshots();
  }

  toggleBusyAllDays(checked: boolean): void {
    this.isBusyAllDays.set(checked);
    this.validationError.set(null);
    if (checked) {
      for (const s of this.dayStates.values()) {
        s.clearAll();
      }
      this.syncSnapshots();
    }
  }

  save(): void {
    const r = this.room();
    if (!r || r.isRevealed) return;

    this.validationError.set(null);
    const blocks = this.isBusyAllDays() ? [] : this.collectBlocks();

    if (!this.isBusyAllDays() && blocks.length === 0) {
      this.validationError.set(this.i18n.t('join.selectSomethingErr'));
      return;
    }

    const wasEdit = this.data()?.hasSubmitted ?? false;
    this.facade.saveHostAvailability(
      this.roomId,
      blocks,
      () => {
        this.toast.success(this.i18n.t(wasEdit ? 'join.updatedToast' : 'join.savedToast'));
        this.router.navigate(['/rooms', this.roomId]);
      },
      (err: ResolvedApiError) => {
        const message = err.key
          ? this.i18n.t(err.key)
          : (err.fallbackText ?? this.i18n.t('common.genericError'));
        this.validationError.set(message);
        this.toast.error(message);
      }
    );
  }

  private initializeDayStates(
    days: readonly string[],
    startHour: number,
    endHour: number,
    existingBlocks: readonly HostHourBlock[]
  ): void {
    this.dayStates = new Map<string, RangeTapState>();
    for (const day of days) {
      const minutesForDay = existingBlocks.filter((b) => b.date === day).map((b) => b.startMinute);
      this.dayStates.set(day, new RangeTapState(startHour * 60, endHour * 60, minutesForDay));
    }
    this.syncSnapshots();
  }

  private syncSnapshots(): void {
    const blocksObj: Record<string, number[]> = {};
    const anchorsObj: Record<string, number | null> = {};
    for (const [day, state] of this.dayStates.entries()) {
      blocksObj[day] = state.getBlocks();
      anchorsObj[day] = state.pendingAnchor;
    }
    this.dayBlocksMap.set(blocksObj);
    this.dayAnchorMap.set(anchorsObj);
  }

  private collectBlocks(): HostHourBlock[] {
    const blocks: HostHourBlock[] = [];
    for (const [date, state] of this.dayStates.entries()) {
      for (const startMinute of state.getBlocks()) {
        blocks.push({ date, startMinute });
      }
    }
    return blocks;
  }
}
