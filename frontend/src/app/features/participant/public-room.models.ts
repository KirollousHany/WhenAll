import { RoomJoinMode } from '../host/host-room.models';

export interface HourBlock {
  date: string; // yyyy-MM-dd
  startMinute: number; // minutes from midnight, step 30 (e.g. 1020 = 5:00 PM, 1050 = 5:30 PM)
}

export interface TimeRange {
  startMinute: number;
  endMinute: number;
}

export interface PendingParticipant {
  id: number;
  displayName: string;
  isHost: boolean;
}

export interface PublicRoom {
  title: string;
  timeZoneId: string;
  dailyStartHour: number;
  dailyEndHour: number;
  joinMode: RoomJoinMode;
  days: string[];
  submittedCount: number;
  expectedParticipants: number;
  isRevealed: boolean;
  unsubmittedParticipants: PendingParticipant[];
  isFull: boolean;
}

export interface ParticipantMe {
  participantId: number;
  displayName: string;
  isHost: boolean;
  blocks: HourBlock[];
  updatedAtUtc: string | null;
}

export interface SubmitAvailabilityResponse {
  editKey: string;
  me: ParticipantMe;
  room: PublicRoom;
}
