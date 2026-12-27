import { Component, computed, inject, signal } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { FormBuilder, FormsModule, ReactiveFormsModule, Validators } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { AuthService } from '../../../core/auth/auth.service';
import { TranslationService } from '../../../core/i18n/translation.service';
import { ResolvedApiError } from '../../../core/ui/api-error.util';
import { ToastService } from '../../../core/ui/toast.service';
import { IconComponent } from '../../../shared/components/icon/icon.component';
import { TimezonePillComponent } from '../../../shared/components/timezone-pill/timezone-pill.component';
import { HostRoomFacade } from '../host-room.facade';
import { RoomJoinMode, formatHourLabel, formatMinuteTime } from '../host-room.models';

@Component({
  selector: 'app-create-room',
  imports: [ReactiveFormsModule, FormsModule, RouterLink, IconComponent, TimezonePillComponent],
  templateUrl: './create-room.component.html',
  styleUrl: './create-room.component.css'
})
export class CreateRoomComponent {
  private readonly fb = inject(FormBuilder);
  readonly auth = inject(AuthService);
  readonly facade = inject(HostRoomFacade);
  readonly i18n = inject(TranslationService);
  private readonly toast = inject(ToastService);
  private readonly router = inject(Router);

  readonly detectedTz = this.detectTimeZone();
  readonly startDate = signal(this.toIsoDate(this.addDays(new Date(), 1)));
  readonly selectedDays = signal<string[]>(this.generateConsecutiveDays(this.startDate(), 5));
  readonly joinMode = signal<RoomJoinMode>('Roster');
  readonly expectedCount = signal(6);
  readonly countError = signal(false);
  readonly friendNames = signal<string[]>([]);
  readonly friendDraft = signal('');
  readonly rosterError = signal<'duplicate' | 'min' | null>(null);
  readonly daysError = signal(false);
  private readonly apiError = signal<ResolvedApiError | null>(null);

  readonly errorMessage = computed(() => {
    const err = this.apiError();
    if (!err) return null;
    return err.key ? this.i18n.t(err.key) : err.fallbackText;
  });

  readonly startHourOptions = Array.from({ length: 24 }, (_, i) => i);
  readonly endHourOptions = Array.from({ length: 24 }, (_, i) => i + 1);
  readonly presets = [3, 5, 7];

  readonly form = this.fb.nonNullable.group({
    title: ['', [Validators.required, Validators.minLength(2), Validators.maxLength(100)]],
    timeZoneId: [this.detectedTz, [Validators.required, Validators.maxLength(64)]],
    dailyStartHour: [17, [Validators.required, Validators.min(0), Validators.max(23)]],
    dailyEndHour: [23, [Validators.required, Validators.min(1), Validators.max(24)]]
  });

  readonly timeZoneOptions = this.buildTimeZoneOptions(this.detectedTz);

  readonly candidateDays = computed(() => this.generateConsecutiveDays(this.startDate(), 14));

  // Reactive signals synced with the select controls so the preview buttons & validation update live.
  private readonly selectedStartHour = toSignal(this.form.controls.dailyStartHour.valueChanges, {
    initialValue: this.form.controls.dailyStartHour.value
  });
  private readonly selectedEndHour = toSignal(this.form.controls.dailyEndHour.valueChanges, {
    initialValue: this.form.controls.dailyEndHour.value
  });

  readonly previewButtons = computed(() => {
    const start = Number(this.selectedStartHour());
    const end = Number(this.selectedEndHour());
    if (end <= start) return [];
    const list: string[] = [];
    for (let m = start * 60; m <= end * 60; m += 30) {
      list.push(formatMinuteTime(m, this.i18n.lang()));
    }
    return list;
  });

  readonly isWindowInvalid = computed(
    () => Number(this.selectedEndHour()) <= Number(this.selectedStartHour())
  );

  readonly totalParticipants = computed(() =>
    this.joinMode() === 'Roster' ? 1 + this.friendNames().length : this.expectedCount()
  );

  setJoinMode(mode: RoomJoinMode): void {
    this.joinMode.set(mode);
    this.rosterError.set(null);
    this.countError.set(false);
  }

  onExpectedCountChange(raw: number | string): void {
    const val = Math.floor(Number(raw));
    this.expectedCount.set(Number.isFinite(val) ? val : 0);
    this.countError.set(false);
  }

  hourOptionLabel(h: number): string {
    return formatHourLabel(h, this.i18n.lang());
  }

  onStartDateChange(value: string): void {
    if (!value) return;
    this.startDate.set(value);
    this.selectedDays.set(this.generateConsecutiveDays(value, 5));
    this.daysError.set(false);
  }

  applyDayPreset(count: number): void {
    this.selectedDays.set(this.generateConsecutiveDays(this.startDate(), count));
    this.daysError.set(false);
  }

  toggleDay(dateIso: string): void {
    this.daysError.set(false);
    this.selectedDays.update((days) => {
      if (days.includes(dateIso)) {
        return days.filter((d) => d !== dateIso);
      }
      if (days.length >= 14) {
        return days;
      }
      return [...days, dateIso].sort();
    });
  }

  formatDayChip(dateIso: string): { weekday: string; label: string } {
    const locale = this.i18n.lang() === 'ar' ? 'ar-EG' : 'en-US';
    const d = new Date(`${dateIso}T12:00:00`);
    return {
      weekday: new Intl.DateTimeFormat(locale, { weekday: 'short' }).format(d),
      label: new Intl.DateTimeFormat(locale, { month: 'short', day: 'numeric' }).format(d)
    };
  }

  addFriend(): void {
    const trimmed = this.friendDraft().trim();
    if (!trimmed) return;

    const normalized = trimmed.toUpperCase();
    const hostNormalized = (this.auth.user()?.displayName ?? '').trim().toUpperCase();
    const exists =
      normalized === hostNormalized ||
      this.friendNames().some((n) => n.trim().toUpperCase() === normalized);

    if (exists) {
      this.rosterError.set('duplicate');
      return;
    }

    if (this.friendNames().length >= 29) {
      return;
    }

    this.rosterError.set(null);
    this.friendNames.update((list) => [...list, trimmed]);
    this.friendDraft.set('');
  }

  removeFriend(name: string): void {
    this.friendNames.update((list) => list.filter((n) => n !== name));
  }

  submit(): void {
    this.apiError.set(null);
    this.rosterError.set(null);
    this.daysError.set(false);
    this.countError.set(false);

    if (this.joinMode() === 'Roster' && this.friendDraft().trim()) {
      this.addFriend();
      if (this.rosterError() === 'duplicate') {
        return;
      }
    }

    if (this.form.invalid || this.isWindowInvalid()) {
      this.form.markAllAsTouched();
      return;
    }

    if (this.selectedDays().length < 1 || this.selectedDays().length > 14) {
      this.daysError.set(true);
      return;
    }

    if (this.joinMode() === 'Roster' && this.friendNames().length < 1) {
      this.rosterError.set('min');
      return;
    }

    if (this.joinMode() === 'OpenCount' && (this.expectedCount() < 2 || this.expectedCount() > 30)) {
      this.countError.set(true);
      return;
    }

    const raw = this.form.getRawValue();
    this.facade.createRoom(
      {
        title: raw.title.trim(),
        timeZoneId: raw.timeZoneId,
        dailyStartHour: Number(raw.dailyStartHour),
        dailyEndHour: Number(raw.dailyEndHour),
        days: this.selectedDays(),
        joinMode: this.joinMode(),
        friendNames: this.joinMode() === 'Roster' ? this.friendNames() : [],
        expectedParticipants: this.joinMode() === 'OpenCount' ? this.expectedCount() : undefined
      },
      (created) => {
        this.toast.success(this.i18n.t('rooms.roomCreatedToast'));
        this.router.navigate(['/rooms', created.id]);
      },
      (err) => {
        this.apiError.set(err);
      }
    );
  }

  private detectTimeZone(): string {
    try {
      return Intl.DateTimeFormat().resolvedOptions().timeZone || 'Africa/Cairo';
    } catch {
      return 'Africa/Cairo';
    }
  }

  private buildTimeZoneOptions(detected: string): string[] {
    const common = [
      detected,
      'Africa/Cairo',
      'Asia/Riyadh',
      'Asia/Dubai',
      'Europe/London',
      'Europe/Paris',
      'Europe/Berlin',
      'America/New_York',
      'America/Los_Angeles',
      'UTC'
    ];
    return [...new Set(common)];
  }

  private addDays(base: Date, days: number): Date {
    const copy = new Date(base);
    copy.setDate(copy.getDate() + days);
    return copy;
  }

  private toIsoDate(d: Date): string {
    const year = d.getFullYear();
    const month = String(d.getMonth() + 1).padStart(2, '0');
    const day = String(d.getDate()).padStart(2, '0');
    return `${year}-${month}-${day}`;
  }

  private generateConsecutiveDays(startIso: string, count: number): string[] {
    const base = new Date(`${startIso}T12:00:00`);
    return Array.from({ length: count }, (_, i) => this.toIsoDate(this.addDays(base, i)));
  }
}
