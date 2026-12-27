import { HttpErrorResponse } from '@angular/common/http';
import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { Router, RouterLink } from '@angular/router';
import { AuthService } from '../../../core/auth/auth.service';
import { TranslationService } from '../../../core/i18n/translation.service';
import { resolveApiError } from '../../../core/ui/api-error.util';
import { ToastService } from '../../../core/ui/toast.service';
import { ConfirmModalComponent } from '../../../shared/components/confirm-modal/confirm-modal.component';
import { EmptyStateComponent } from '../../../shared/components/empty-state/empty-state.component';
import { ErrorStateComponent } from '../../../shared/components/error-state/error-state.component';
import { IconComponent } from '../../../shared/components/icon/icon.component';
import { SkeletonComponent } from '../../../shared/components/skeleton/skeleton.component';
import { StatusBadgeComponent } from '../../../shared/components/status-badge/status-badge.component';
import { TimezonePillComponent } from '../../../shared/components/timezone-pill/timezone-pill.component';
import { HostRoomFacade } from '../host-room.facade';
import { RoomSummary, formatHourRange } from '../host-room.models';

@Component({
  selector: 'app-my-rooms',
  imports: [
    RouterLink,
    EmptyStateComponent,
    ErrorStateComponent,
    ConfirmModalComponent,
    SkeletonComponent,
    StatusBadgeComponent,
    TimezonePillComponent,
    IconComponent
  ],
  templateUrl: './my-rooms.component.html',
  styleUrl: './my-rooms.component.css'
})
export class MyRoomsComponent implements OnInit {
  readonly auth = inject(AuthService);
  readonly facade = inject(HostRoomFacade);
  readonly i18n = inject(TranslationService);
  private readonly toast = inject(ToastService);
  private readonly router = inject(Router);

  readonly confirmDeleteAccountOpen = signal(false);
  readonly isDeletingAccount = signal(false);
  readonly roomToDelete = signal<RoomSummary | null>(null);
  readonly copiedRoomId = signal<number | null>(null);

  readonly errorMessage = computed(() => {
    const err = this.facade.error();
    if (!err) return null;
    return err.key ? this.i18n.t(err.key) : (err.fallbackText ?? this.i18n.t('common.genericError'));
  });

  ngOnInit(): void {
    this.facade.loadRooms();
  }

  formatWindow(room: RoomSummary): string {
    return formatHourRange(room.dailyStartHour, room.dailyEndHour, this.i18n.lang());
  }

  formatDateRange(room: RoomSummary): string {
    const locale = this.i18n.lang() === 'ar' ? 'ar-EG' : 'en-US';
    const fmt = new Intl.DateTimeFormat(locale, { month: 'short', day: 'numeric' });
    const start = new Date(`${room.firstDay}T12:00:00`);
    const end = new Date(`${room.lastDay}T12:00:00`);
    if (room.firstDay === room.lastDay) {
      return fmt.format(start);
    }
    return `${fmt.format(start)} – ${fmt.format(end)}`;
  }

  progressRatio(room: RoomSummary): number {
    if (room.expectedParticipants <= 0) return 0;
    return Math.min(1, room.submittedCount / room.expectedParticipants);
  }

  async copyShareLink(room: RoomSummary): Promise<void> {
    const url = `${window.location.origin}/r/${room.publicToken}`;
    try {
      await navigator.clipboard.writeText(url);
      this.copiedRoomId.set(room.id);
      this.toast.success(this.i18n.t('rooms.linkCopiedToast'));
      setTimeout(() => {
        if (this.copiedRoomId() === room.id) {
          this.copiedRoomId.set(null);
        }
      }, 2000);
    } catch {
      this.toast.error(this.i18n.t('common.genericError'));
    }
  }

  confirmDeleteRoom(): void {
    const target = this.roomToDelete();
    if (!target) return;

    this.facade.deleteRoom(
      target.id,
      () => {
        this.roomToDelete.set(null);
        this.toast.success(this.i18n.t('rooms.roomDeletedToast'));
      },
      (err) => {
        this.roomToDelete.set(null);
        const msg = err.key ? this.i18n.t(err.key) : (err.fallbackText ?? this.i18n.t('common.genericError'));
        this.toast.error(msg);
      }
    );
  }

  confirmDeleteAccount(): void {
    this.isDeletingAccount.set(true);
    this.auth.deleteAccount().subscribe({
      next: () => {
        this.isDeletingAccount.set(false);
        this.confirmDeleteAccountOpen.set(false);
        this.toast.success(this.i18n.t('auth.accountDeletedToast'));
        this.router.navigateByUrl('/');
      },
      error: (err: HttpErrorResponse) => {
        this.isDeletingAccount.set(false);
        const resolved = resolveApiError(err);
        const message = resolved.key
          ? this.i18n.t(resolved.key)
          : (resolved.fallbackText ?? this.i18n.t('common.genericError'));
        this.toast.error(message);
      }
    });
  }
}
