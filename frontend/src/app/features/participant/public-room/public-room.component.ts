import { Component, DestroyRef, OnInit, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute } from '@angular/router';
import { filter, fromEvent, merge, timer } from 'rxjs';
import { TranslationService } from '../../../core/i18n/translation.service';
import { ResolvedApiError } from '../../../core/ui/api-error.util';
import { ToastService } from '../../../core/ui/toast.service';
import { EmptyStateComponent } from '../../../shared/components/empty-state/empty-state.component';
import { ErrorStateComponent } from '../../../shared/components/error-state/error-state.component';
import { IconComponent } from '../../../shared/components/icon/icon.component';
import { SkeletonComponent } from '../../../shared/components/skeleton/skeleton.component';
import { TimezonePillComponent } from '../../../shared/components/timezone-pill/timezone-pill.component';
import { ParticipantRoomFacade } from '../participant-room.facade';
import { HourBlock, PendingParticipant, TimeRange } from '../public-room.models';
import { DayRangeCardComponent } from '../range-tap-selector/day-range-card.component';
import { RangeTapState } from '../range-tap-selector/range-tap.state';

// Container (Smart) component: connects ParticipantRoomFacade, RangeTapState FSM map, and visibility-aware polling.
@Component({
  selector: 'app-public-room',
  imports: [
    FormsModule,
    DayRangeCardComponent,
    EmptyStateComponent,
    ErrorStateComponent,
    SkeletonComponent,
    TimezonePillComponent,
    IconComponent
  ],
  templateUrl: './public-room.component.html',
  styleUrl: './public-room.component.css'
})
export class PublicRoomComponent implements OnInit {
  private readonly route = inject(ActivatedRoute);
  private readonly destroyRef = inject(DestroyRef);
  private readonly toast = inject(ToastService);
  readonly facade = inject(ParticipantRoomFacade);
  readonly i18n = inject(TranslationService);

  private token = '';
  private dayStates = new Map<string, RangeTapState>();

  readonly selectedCandidate = signal<PendingParticipant | null>(null);
  readonly openNameDraft = signal('');
  readonly confirmedOpenName = signal<string | null>(null);
  readonly isBusyAllDays = signal(false);
  readonly justSaved = signal(false);
  readonly validationError = signal<string | null>(null);
  readonly dayBlocksMap = signal<Record<string, number[]>>({});
  readonly dayAnchorMap = signal<Record<string, number | null>>({});

  readonly room = this.facade.room;
  readonly me = this.facade.me;

  readonly isEditMode = computed(() => this.me() !== null);

  readonly activeName = computed(
    () =>
      this.me()?.displayName ??
      this.selectedCandidate()?.displayName ??
      this.confirmedOpenName() ??
      null
  );

  readonly totalSelectedBlocks = computed(() =>
    Object.values(this.dayBlocksMap()).reduce((sum, list) => sum + list.length, 0)
  );

  readonly progressRatio = computed(() => {
    const r = this.room();
    if (!r || r.expectedParticipants <= 0) return 0;
    return Math.min(1, r.submittedCount / r.expectedParticipants);
  });

  readonly errorMessage = computed(() => {
    const err = this.facade.error();
    if (!err) return null;
    return err.key ? this.i18n.t(err.key) : (err.fallbackText ?? this.i18n.t('common.genericError'));
  });

  ngOnInit(): void {
    this.token = this.route.snapshot.paramMap.get('token') ?? '';

    this.load();
    this.setupVisibilityAwarePolling();
  }

  load(): void {
    this.justSaved.set(false);
    this.validationError.set(null);
    this.selectedCandidate.set(null);
    this.facade.loadRoomAndSession(this.token);

    // Wait briefly for initial load signals to hydrate day FSMs.
    const watch = timer(50, 50)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe(() => {
        if (this.facade.isLoading()) return;
        watch.unsubscribe();

        const r = this.room();
        if (!r) return;

        const existingMe = this.me();
        this.initializeDayStates(r.days, r.dailyStartHour, r.dailyEndHour, existingMe?.blocks ?? []);

        if (existingMe && existingMe.blocks.length === 0) {
          this.isBusyAllDays.set(true);
        }
      });
  }

  selectCandidate(candidate: PendingParticipant): void {
    const r = this.room();
    if (!r) return;
    this.selectedCandidate.set(candidate);
    this.justSaved.set(false);
    this.validationError.set(null);
    this.isBusyAllDays.set(false);
    this.initializeDayStates(r.days, r.dailyStartHour, r.dailyEndHour, []);
  }

  clearSelection(): void {
    this.selectedCandidate.set(null);
    this.confirmedOpenName.set(null);
    this.justSaved.set(false);
    this.validationError.set(null);
  }

  continueWithOpenName(): void {
    const r = this.room();
    if (!r) return;
    const trimmed = this.openNameDraft().trim();
    if (trimmed.length < 1 || trimmed.length > 50) {
      this.validationError.set(this.i18n.t('join.openNameErr'));
      return;
    }
    this.validationError.set(null);
    this.confirmedOpenName.set(trimmed);
    this.justSaved.set(false);
    this.isBusyAllDays.set(false);
    this.initializeDayStates(r.days, r.dailyStartHour, r.dailyEndHour, []);
  }

  onPointTapped(dateIso: string, pointHour: number): void {
    if (this.isBusyAllDays()) return;
    const state = this.dayStates.get(dateIso);
    if (!state) return;

    // Only one day can hold a pending anchor at a time so phone taps never feel confusing.
    for (const [key, other] of this.dayStates.entries()) {
      if (key !== dateIso && other.pendingAnchor !== null) {
        other.tapPoint(other.pendingAnchor);
      }
    }

    state.tapPoint(pointHour);
    this.validationError.set(null);
    this.justSaved.set(false);
    this.syncSnapshots();
  }

  onRangeRemoved(dateIso: string, range: TimeRange): void {
    const state = this.dayStates.get(dateIso);
    if (!state) return;
    state.removeRange(range);
    this.justSaved.set(false);
    this.syncSnapshots();
  }

  onDayCleared(dateIso: string): void {
    const state = this.dayStates.get(dateIso);
    if (!state) return;
    state.clearAll();
    this.justSaved.set(false);
    this.syncSnapshots();
  }

  toggleBusyAllDays(checked: boolean): void {
    this.isBusyAllDays.set(checked);
    this.validationError.set(null);
    this.justSaved.set(false);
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

    if (this.isEditMode()) {
      this.facade.updateMyAvailability(
        this.token,
        blocks,
        () => {
          this.justSaved.set(true);
          this.toast.success(this.i18n.t('join.updatedToast'));
        },
        (err) => this.handleSaveError(err)
      );
      return;
    }

    const openName = this.confirmedOpenName();
    if (r.joinMode === 'OpenCount' && openName) {
      this.facade.joinOpenRoom(
        this.token,
        openName,
        blocks,
        () => {
          this.confirmedOpenName.set(null);
          this.openNameDraft.set('');
          this.justSaved.set(true);
          this.toast.success(this.i18n.t('join.savedToast'));
        },
        (err, status) => {
          if (status === 409) {
            this.confirmedOpenName.set(null);
          }
          this.handleSaveError(err);
        }
      );
      return;
    }

    const candidate = this.selectedCandidate();
    if (!candidate) return;

    this.facade.submitFirstTime(
      this.token,
      candidate.id,
      blocks,
      () => {
        this.selectedCandidate.set(null);
        this.justSaved.set(true);
        this.toast.success(this.i18n.t('join.savedToast'));
      },
      (err, status) => {
        if (status === 409) {
          this.selectedCandidate.set(null);
        }
        this.handleSaveError(err);
      }
    );
  }

  private handleSaveError(err: ResolvedApiError): void {
    const message = err.key
      ? this.i18n.t(err.key)
      : (err.fallbackText ?? this.i18n.t('common.genericError'));
    this.validationError.set(message);
    this.toast.error(message);
  }

  private initializeDayStates(
    days: readonly string[],
    startHour: number,
    endHour: number,
    existingBlocks: readonly HourBlock[]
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

  private collectBlocks(): HourBlock[] {
    const blocks: HourBlock[] = [];
    for (const [date, state] of this.dayStates.entries()) {
      for (const startMinute of state.getBlocks()) {
        blocks.push({ date, startMinute });
      }
    }
    return blocks;
  }

  // Observer pattern: lightweight 10s + tab-focus polling instead of SignalR WebSockets.
  private setupVisibilityAwarePolling(): void {
    merge(timer(10_000, 10_000), fromEvent(document, 'visibilitychange'))
      .pipe(
        filter(() => {
          const r = this.room();
          return document.visibilityState === 'visible' && !!r && !r.isRevealed;
        }),
        takeUntilDestroyed(this.destroyRef)
      )
      .subscribe(() => this.facade.refreshProgress(this.token));
  }
}
