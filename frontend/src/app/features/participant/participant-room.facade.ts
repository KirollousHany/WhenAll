import { HttpClient, HttpErrorResponse, HttpHeaders } from '@angular/common/http';
import { Injectable, inject, signal } from '@angular/core';
import { API_BASE_URL } from '../../core/config/api.config';
import { ResolvedApiError, resolveApiError } from '../../core/ui/api-error.util';
import { EditKeyStorageService } from './edit-key-storage.service';
import {
  HourBlock,
  ParticipantMe,
  PublicRoom,
  SubmitAvailabilityResponse
} from './public-room.models';

const EDIT_KEY_HEADER = 'X-Participant-Edit-Key';

// Reactive Signal Facade pattern: hides HTTP calls, edit-key headers, and localStorage persistence.
@Injectable({ providedIn: 'root' })
export class ParticipantRoomFacade {
  private readonly http = inject(HttpClient);
  private readonly editKeyStorage = inject(EditKeyStorageService);
  private readonly baseUrl = `${API_BASE_URL}/api/public/rooms`;

  private readonly _room = signal<PublicRoom | null>(null);
  private readonly _me = signal<ParticipantMe | null>(null);
  private readonly _isLoading = signal(false);
  private readonly _isSaving = signal(false);
  private readonly _error = signal<ResolvedApiError | null>(null);

  readonly room = this._room.asReadonly();
  readonly me = this._me.asReadonly();
  readonly isLoading = this._isLoading.asReadonly();
  readonly isSaving = this._isSaving.asReadonly();
  readonly error = this._error.asReadonly();

  loadRoomAndSession(token: string): void {
    this._isLoading.set(true);
    this._error.set(null);
    this._me.set(null);

    this.http.get<PublicRoom>(`${this.baseUrl}/${token}`).subscribe({
      next: (room) => {
        this._room.set(room);
        const savedKey = this.editKeyStorage.get(token);
        if (!savedKey) {
          this._isLoading.set(false);
          return;
        }

        const headers = new HttpHeaders({ [EDIT_KEY_HEADER]: savedKey });
        this.http.get<ParticipantMe>(`${this.baseUrl}/${token}/me`, { headers }).subscribe({
          next: (me) => {
            this._me.set(me);
            this._isLoading.set(false);
          },
          error: () => {
            // Clear stale/invalid key cleanly so the user isn't stuck on an error screen.
            this.editKeyStorage.remove(token);
            this._isLoading.set(false);
          }
        });
      },
      error: (err: HttpErrorResponse) => {
        this._room.set(null);
        this._isLoading.set(false);
        this._error.set(resolveApiError(err));
      }
    });
  }

  refreshProgress(token: string): void {
    this.http.get<PublicRoom>(`${this.baseUrl}/${token}`).subscribe({
      next: (room) => this._room.set(room),
      error: () => {
        // Silent ignore on background progress polls so transient glitches don't disturb editing.
      }
    });
  }

  submitFirstTime(
    token: string,
    participantId: number,
    blocks: HourBlock[],
    onSuccess: (res: SubmitAvailabilityResponse) => void,
    onError: (err: ResolvedApiError, status: number) => void
  ): void {
    this._isSaving.set(true);

    this.http
      .post<SubmitAvailabilityResponse>(`${this.baseUrl}/${token}/participants/${participantId}/submit`, {
        blocks
      })
      .subscribe({
        next: (res) => {
          this.editKeyStorage.set(token, res.editKey);
          this._me.set(res.me);
          this._room.set(res.room);
          this._isSaving.set(false);
          onSuccess(res);
        },
        error: (err: HttpErrorResponse) => {
          this._isSaving.set(false);
          if (err.status === 409) {
            this.refreshProgress(token);
          }
          onError(resolveApiError(err), err.status);
        }
      });
  }

  joinOpenRoom(
    token: string,
    displayName: string,
    blocks: HourBlock[],
    onSuccess: (res: SubmitAvailabilityResponse) => void,
    onError: (err: ResolvedApiError, status: number) => void
  ): void {
    this._isSaving.set(true);

    this.http
      .post<SubmitAvailabilityResponse>(`${this.baseUrl}/${token}/join`, {
        displayName: displayName.trim(),
        blocks
      })
      .subscribe({
        next: (res) => {
          this.editKeyStorage.set(token, res.editKey);
          this._me.set(res.me);
          this._room.set(res.room);
          this._isSaving.set(false);
          onSuccess(res);
        },
        error: (err: HttpErrorResponse) => {
          this._isSaving.set(false);
          if (err.status === 409) {
            this.refreshProgress(token);
          }
          onError(resolveApiError(err), err.status);
        }
      });
  }

  updateMyAvailability(
    token: string,
    blocks: HourBlock[],
    onSuccess: (me: ParticipantMe) => void,
    onError: (err: ResolvedApiError, status: number) => void
  ): void {
    const editKey = this.editKeyStorage.get(token);
    if (!editKey) {
      onError({ key: 'err.invalidEditKey', fallbackText: null }, 401);
      return;
    }

    this._isSaving.set(true);
    const headers = new HttpHeaders({ [EDIT_KEY_HEADER]: editKey });

    this.http
      .put<ParticipantMe>(`${this.baseUrl}/${token}/participants/me`, { blocks }, { headers })
      .subscribe({
        next: (me) => {
          this._me.set(me);
          this._isSaving.set(false);
          onSuccess(me);
        },
        error: (err: HttpErrorResponse) => {
          this._isSaving.set(false);
          onError(resolveApiError(err), err.status);
        }
      });
  }

  forgetLocalSession(token: string): void {
    this.editKeyStorage.remove(token);
    this._me.set(null);
  }
}
