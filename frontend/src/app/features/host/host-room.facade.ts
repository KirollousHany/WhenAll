import { HttpClient, HttpErrorResponse } from '@angular/common/http';
import { Injectable, inject, signal } from '@angular/core';
import { API_BASE_URL } from '../../core/config/api.config';
import { ResolvedApiError, resolveApiError } from '../../core/ui/api-error.util';
import {
  CreateRoomRequest,
  HostAvailability,
  HostHourBlock,
  RoomDetail,
  RoomResults,
  RoomSummary
} from './host-room.models';

// Reactive Signal Facade pattern: shields host components from HTTP calls and error mapping.
@Injectable({ providedIn: 'root' })
export class HostRoomFacade {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = `${API_BASE_URL}/api/rooms`;

  private readonly _rooms = signal<RoomSummary[]>([]);
  private readonly _selectedRoom = signal<RoomDetail | null>(null);
  private readonly _hostAvailability = signal<HostAvailability | null>(null);
  private readonly _results = signal<RoomResults | null>(null);
  private readonly _isLoading = signal(false);
  private readonly _isLoadingResults = signal(false);
  private readonly _isSaving = signal(false);
  private readonly _error = signal<ResolvedApiError | null>(null);
  private readonly _resultsError = signal<ResolvedApiError | null>(null);

  readonly rooms = this._rooms.asReadonly();
  readonly selectedRoom = this._selectedRoom.asReadonly();
  readonly hostAvailability = this._hostAvailability.asReadonly();
  readonly results = this._results.asReadonly();
  readonly isLoading = this._isLoading.asReadonly();
  readonly isLoadingResults = this._isLoadingResults.asReadonly();
  readonly isSaving = this._isSaving.asReadonly();
  readonly error = this._error.asReadonly();
  readonly resultsError = this._resultsError.asReadonly();

  loadRooms(): void {
    this._isLoading.set(true);
    this._error.set(null);

    this.http.get<RoomSummary[]>(this.baseUrl).subscribe({
      next: (list) => {
        this._rooms.set(list);
        this._isLoading.set(false);
      },
      error: (err: HttpErrorResponse) => {
        this._isLoading.set(false);
        this._error.set(resolveApiError(err));
      }
    });
  }

  loadRoom(roomId: number, silent = false, onLoaded?: (detail: RoomDetail) => void): void {
    if (!silent) {
      this._isLoading.set(true);
      this._error.set(null);
      this._selectedRoom.set(null);
      this._results.set(null);
      this._resultsError.set(null);
    }

    this.http.get<RoomDetail>(`${this.baseUrl}/${roomId}`).subscribe({
      next: (detail) => {
        this._selectedRoom.set(detail);
        if (!silent) {
          this._isLoading.set(false);
        }
        onLoaded?.(detail);
      },
      error: (err: HttpErrorResponse) => {
        if (!silent) {
          this._isLoading.set(false);
          this._error.set(resolveApiError(err));
        }
      }
    });
  }

  revealRoom(
    roomId: number,
    confirmEarly: boolean,
    onSuccess: (updated: RoomDetail) => void,
    onError: (err: ResolvedApiError) => void
  ): void {
    this._isSaving.set(true);

    this.http
      .post<RoomDetail>(`${this.baseUrl}/${roomId}/reveal`, { confirmEarly })
      .subscribe({
        next: (updated) => {
          this._selectedRoom.set(updated);
          this._rooms.update((list) =>
            list.map((r) =>
              r.id === updated.id
                ? {
                    ...r,
                    status: updated.status,
                    submittedCount: updated.submittedCount
                  }
                : r
            )
          );
          this._isSaving.set(false);
          onSuccess(updated);
        },
        error: (err: HttpErrorResponse) => {
          this._isSaving.set(false);
          onError(resolveApiError(err));
        }
      });
  }

  loadResults(roomId: number): void {
    this._isLoadingResults.set(true);
    this._resultsError.set(null);

    this.http.get<RoomResults>(`${this.baseUrl}/${roomId}/results`).subscribe({
      next: (results) => {
        this._results.set(results);
        this._isLoadingResults.set(false);
      },
      error: (err: HttpErrorResponse) => {
        this._isLoadingResults.set(false);
        this._resultsError.set(resolveApiError(err));
      }
    });
  }

  createRoom(
    request: CreateRoomRequest,
    onSuccess: (created: RoomDetail) => void,
    onError: (err: ResolvedApiError) => void
  ): void {
    this._isSaving.set(true);
    this._error.set(null);

    this.http.post<RoomDetail>(this.baseUrl, request).subscribe({
      next: (created) => {
        this._selectedRoom.set(created);
        this._isSaving.set(false);
        onSuccess(created);
      },
      error: (err: HttpErrorResponse) => {
        this._isSaving.set(false);
        const resolved = resolveApiError(err);
        this._error.set(resolved);
        onError(resolved);
      }
    });
  }

  loadHostAvailability(roomId: number, onLoaded?: (data: HostAvailability) => void): void {
    this._isLoading.set(true);
    this._error.set(null);
    this._hostAvailability.set(null);

    this.http.get<HostAvailability>(`${this.baseUrl}/${roomId}/my-availability`).subscribe({
      next: (data) => {
        this._hostAvailability.set(data);
        this._selectedRoom.set(data.room);
        this._isLoading.set(false);
        onLoaded?.(data);
      },
      error: (err: HttpErrorResponse) => {
        this._isLoading.set(false);
        this._error.set(resolveApiError(err));
      }
    });
  }

  saveHostAvailability(
    roomId: number,
    blocks: HostHourBlock[],
    onSuccess: (data: HostAvailability) => void,
    onError: (err: ResolvedApiError) => void
  ): void {
    this._isSaving.set(true);

    this.http
      .put<HostAvailability>(`${this.baseUrl}/${roomId}/my-availability`, { blocks })
      .subscribe({
        next: (data) => {
          this._hostAvailability.set(data);
          this._selectedRoom.set(data.room);
          this._isSaving.set(false);
          onSuccess(data);
        },
        error: (err: HttpErrorResponse) => {
          this._isSaving.set(false);
          onError(resolveApiError(err));
        }
      });
  }

  deleteRoom(
    roomId: number,
    onSuccess: () => void,
    onError: (err: ResolvedApiError) => void
  ): void {
    this._isSaving.set(true);

    this.http.delete<void>(`${this.baseUrl}/${roomId}`).subscribe({
      next: () => {
        this._rooms.update((list) => list.filter((r) => r.id !== roomId));
        if (this._selectedRoom()?.id === roomId) {
          this._selectedRoom.set(null);
        }
        this._isSaving.set(false);
        onSuccess();
      },
      error: (err: HttpErrorResponse) => {
        this._isSaving.set(false);
        onError(resolveApiError(err));
      }
    });
  }
}
