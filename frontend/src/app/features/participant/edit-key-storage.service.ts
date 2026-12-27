import { Injectable } from '@angular/core';

const KEY_PREFIX = 'whenall:edit:';

@Injectable({ providedIn: 'root' })
export class EditKeyStorageService {
  get(roomToken: string): string | null {
    try {
      return localStorage.getItem(`${KEY_PREFIX}${roomToken}`);
    } catch {
      return null;
    }
  }

  set(roomToken: string, editKey: string): void {
    try {
      localStorage.setItem(`${KEY_PREFIX}${roomToken}`, editKey);
    } catch {
      // Ignore storage errors in restricted browsing modes
    }
  }

  remove(roomToken: string): void {
    try {
      localStorage.removeItem(`${KEY_PREFIX}${roomToken}`);
    } catch {
      // Ignore storage errors
    }
  }
}
