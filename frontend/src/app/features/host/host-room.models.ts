export type RoomStatus = 'Collecting' | 'Ready' | 'Revealed';
export type RoomJoinMode = 'Roster' | 'OpenCount';

export interface CreateRoomRequest {
  title: string;
  timeZoneId: string;
  dailyStartHour: number;
  dailyEndHour: number;
  days: string[]; // yyyy-MM-dd
  joinMode: RoomJoinMode;
  friendNames?: string[];
  expectedParticipants?: number;
}

export interface RoomSummary {
  id: number;
  publicToken: string;
  title: string;
  timeZoneId: string;
  dailyStartHour: number;
  dailyEndHour: number;
  joinMode: RoomJoinMode;
  status: RoomStatus;
  submittedCount: number;
  expectedParticipants: number;
  firstDay: string;
  lastDay: string;
  dayCount: number;
  createdAtUtc: string;
}

export interface RoomParticipant {
  id: number;
  displayName: string;
  isHost: boolean;
  hasSubmitted: boolean;
  submittedAtUtc: string | null;
}

export interface RoomDetail {
  id: number;
  publicToken: string;
  title: string;
  timeZoneId: string;
  dailyStartHour: number;
  dailyEndHour: number;
  joinMode: RoomJoinMode;
  status: RoomStatus;
  isRevealed: boolean;
  submittedCount: number;
  expectedParticipants: number;
  days: string[];
  submittedParticipants: RoomParticipant[];
  pendingParticipants: RoomParticipant[];
  createdAtUtc: string;
}

export interface HostHourBlock {
  date: string;
  startMinute: number;
}

export interface HostAvailability {
  room: RoomDetail;
  hasSubmitted: boolean;
  blocks: HostHourBlock[];
}

export type MatchTier =
  | 'NoSubmissions'
  | 'NoAvailability'
  | 'FullMatch'
  | 'PartialMatch'
  | 'BelowHalfFallback';

export interface MatchedWindow {
  date: string;
  startMinute: number;
  endMinute: number;
  durationMinutes: number;
  freeCount: number;
  totalSubmitted: number;
  availableNames: string[];
  unavailableNames: string[];
}

export interface RoomResults {
  roomId: number;
  title: string;
  timeZoneId: string;
  tier: MatchTier;
  reachedHalfGroup: boolean;
  totalSubmitted: number;
  expectedParticipants: number;
  halfThreshold: number;
  isEarlyReveal: boolean;
  didNotSubmitNames: string[];
  windows: MatchedWindow[];
  additionalPartialWindows: MatchedWindow[];
}

export function formatHourLabel(hour: number, lang: 'en' | 'ar'): string {
  const normalized = hour === 24 ? 0 : hour;
  const suffix = lang === 'ar' ? (normalized < 12 ? 'ص' : 'م') : normalized < 12 ? 'AM' : 'PM';
  const h12 = normalized % 12 === 0 ? 12 : normalized % 12;
  return `${h12} ${suffix}`;
}

export function formatHourRange(startHour: number, endHour: number, lang: 'en' | 'ar'): string {
  return formatMinuteRange(startHour * 60, endHour * 60, lang);
}

export function formatMinuteTime(totalMinutes: number, lang: 'en' | 'ar'): string {
  const clamped = totalMinutes === 1440 ? 0 : totalMinutes;
  const hour24 = Math.floor(clamped / 60);
  const minute = clamped % 60;
  const suffix = lang === 'ar' ? (hour24 < 12 ? 'ص' : 'م') : hour24 < 12 ? 'AM' : 'PM';
  const h12 = hour24 % 12 === 0 ? 12 : hour24 % 12;
  const mm = String(minute).padStart(2, '0');
  return `${h12}:${mm} ${suffix}`;
}

export function formatMinuteRange(startMinute: number, endMinute: number, lang: 'en' | 'ar'): string {
  return `${formatMinuteTime(startMinute, lang)} – ${formatMinuteTime(endMinute, lang)}`;
}
