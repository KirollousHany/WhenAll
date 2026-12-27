import { Component, DestroyRef, OnInit, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { filter, fromEvent, merge, timer } from 'rxjs';
import { TranslationService } from '../../../core/i18n/translation.service';
import { ToastService } from '../../../core/ui/toast.service';
import { ConfirmModalComponent } from '../../../shared/components/confirm-modal/confirm-modal.component';
import { ErrorStateComponent } from '../../../shared/components/error-state/error-state.component';
import { IconComponent } from '../../../shared/components/icon/icon.component';
import { SkeletonComponent } from '../../../shared/components/skeleton/skeleton.component';
import { StatusBadgeComponent } from '../../../shared/components/status-badge/status-badge.component';
import { TimezonePillComponent } from '../../../shared/components/timezone-pill/timezone-pill.component';
import { HostRoomFacade } from '../host-room.facade';
import { formatHourRange } from '../host-room.models';
import { RoomResultsPanelComponent } from '../room-results/room-results-panel.component';

@Component({
  selector: 'app-room-detail',
  imports: [
    RouterLink,
    SkeletonComponent,
    ErrorStateComponent,
    StatusBadgeComponent,
    TimezonePillComponent,
    ConfirmModalComponent,
    RoomResultsPanelComponent,
    IconComponent
  ],
  templateUrl: './room-detail.component.html',
  styleUrl: './room-detail.component.css'
})
export class RoomDetailComponent implements OnInit {
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly destroyRef = inject(DestroyRef);
  private readonly toast = inject(ToastService);
  readonly facade = inject(HostRoomFacade);
  readonly i18n = inject(TranslationService);

  readonly confirmDeleteOpen = signal(false);
  readonly confirmEarlyRevealOpen = signal(false);
  readonly copied = signal(false);

  private roomId = 0;

  readonly room = this.facade.selectedRoom;

  readonly shareUrl = computed(() => {
    const r = this.room();
    return r ? `${window.location.origin}/r/${r.publicToken}` : '';
  });

  readonly errorMessage = computed(() => {
    const err = this.facade.error();
    if (!err) return null;
    return err.key ? this.i18n.t(err.key) : (err.fallbackText ?? this.i18n.t('common.genericError'));
  });

  readonly resultsErrorMessage = computed(() => {
    const err = this.facade.resultsError();
    if (!err) return null;
    return err.key ? this.i18n.t(err.key) : (err.fallbackText ?? this.i18n.t('common.genericError'));
  });

  readonly pendingNamesText = computed(
    () => this.room()?.pendingParticipants.map((p) => p.displayName).join(', ') ?? ''
  );

  readonly remainingCount = computed(() => {
    const r = this.room();
    if (!r) return 0;
    return Math.max(0, r.expectedParticipants - r.submittedCount);
  });

  readonly unnamedSpotsRemaining = computed(() => {
    const r = this.room();
    if (!r) return 0;
    return Math.max(0, this.remainingCount() - r.pendingParticipants.length);
  });

  readonly windowLabel = computed(() => {
    const r = this.room();
    return r ? formatHourRange(r.dailyStartHour, r.dailyEndHour, this.i18n.lang()) : '';
  });

  readonly progressRatio = computed(() => {
    const r = this.room();
    if (!r || r.expectedParticipants <= 0) return 0;
    return Math.min(1, r.submittedCount / r.expectedParticipants);
  });

  readonly hostPending = computed(() =>
    this.room()?.pendingParticipants.some((p) => p.isHost) ?? false
  );

  ngOnInit(): void {
    this.roomId = Number(this.route.snapshot.paramMap.get('id'));
    this.reload();

    // Observer pattern: refresh host room progress lightly every 10s + on tab focus while collecting.
    merge(timer(10_000, 10_000), fromEvent(document, 'visibilitychange'))
      .pipe(
        filter(() => {
          const r = this.room();
          return (
            document.visibilityState === 'visible' &&
            this.roomId > 0 &&
            !!r &&
            r.status === 'Collecting'
          );
        }),
        takeUntilDestroyed(this.destroyRef)
      )
      .subscribe(() => this.facade.loadRoom(this.roomId, true));
  }

  reload(): void {
    if (this.roomId > 0) {
      this.facade.loadRoom(this.roomId, false, (detail) => {
        if (detail.isRevealed) {
          this.facade.loadResults(detail.id);
        }
      });
    }
  }

  onRevealRequested(needsEarlyConfirm: boolean): void {
    if (needsEarlyConfirm) {
      this.confirmEarlyRevealOpen.set(true);
      return;
    }
    this.performReveal(false);
  }

  confirmEarlyReveal(): void {
    this.performReveal(true);
  }

  retryResults(): void {
    const r = this.room();
    if (r) {
      this.facade.loadResults(r.id);
    }
  }

  private performReveal(confirmEarly: boolean): void {
    const r = this.room();
    if (!r) return;

    this.facade.revealRoom(
      r.id,
      confirmEarly,
      (updated) => {
        this.confirmEarlyRevealOpen.set(false);
        this.toast.success(this.i18n.t('results.revealedToast'));
        this.facade.loadResults(updated.id);
      },
      (err) => {
        this.confirmEarlyRevealOpen.set(false);
        const msg = err.key ? this.i18n.t(err.key) : (err.fallbackText ?? this.i18n.t('common.genericError'));
        this.toast.error(msg);
      }
    );
  }

  formatDay(dateIso: string): string {
    const locale = this.i18n.lang() === 'ar' ? 'ar-EG' : 'en-US';
    const d = new Date(`${dateIso}T12:00:00`);
    return new Intl.DateTimeFormat(locale, { weekday: 'short', month: 'short', day: 'numeric' }).format(d);
  }

  async copyLink(): Promise<void> {
    const url = this.shareUrl();
    if (!url) return;
    try {
      await navigator.clipboard.writeText(url);
      this.copied.set(true);
      this.toast.success(this.i18n.t('rooms.linkCopiedToast'));
      setTimeout(() => this.copied.set(false), 2000);
    } catch {
      this.toast.error(this.i18n.t('common.genericError'));
    }
  }

  confirmDelete(): void {
    const r = this.room();
    if (!r) return;

    this.facade.deleteRoom(
      r.id,
      () => {
        this.confirmDeleteOpen.set(false);
        this.toast.success(this.i18n.t('rooms.roomDeletedToast'));
        this.router.navigateByUrl('/rooms');
      },
      (err) => {
        this.confirmDeleteOpen.set(false);
        const msg = err.key ? this.i18n.t(err.key) : (err.fallbackText ?? this.i18n.t('common.genericError'));
        this.toast.error(msg);
      }
    );
  }
}
