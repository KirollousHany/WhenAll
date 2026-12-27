import { HttpClient } from '@angular/common/http';
import { Injectable, computed, inject, signal } from '@angular/core';
import { Router } from '@angular/router';
import { Observable, tap } from 'rxjs';
import { API_BASE_URL } from '../config/api.config';
import { TranslationService } from '../i18n/translation.service';
import { ToastService } from '../ui/toast.service';
import {
  AuthResponse,
  LoginRequest,
  RegisterRequest,
  StoredSession
} from './auth.models';

const SESSION_KEY = 'whenall:session';

// Reactive Signal Facade pattern: encapsulates JWT storage, expiry checks, and auth API calls.
@Injectable({ providedIn: 'root' })
export class AuthService {
  private readonly http = inject(HttpClient);
  private readonly router = inject(Router);
  private readonly toast = inject(ToastService);
  private readonly i18n = inject(TranslationService);

  private readonly _session = signal<StoredSession | null>(this.readInitialSession());

  readonly session = this._session.asReadonly();
  readonly user = computed(() => this._session()?.user ?? null);
  readonly token = computed(() => this._session()?.token ?? null);
  readonly isAuthenticated = computed(() => this._session() !== null);

  register(payload: RegisterRequest): Observable<AuthResponse> {
    return this.http
      .post<AuthResponse>(`${API_BASE_URL}/api/auth/register`, payload)
      .pipe(tap((res) => this.persistSession(res)));
  }

  login(payload: LoginRequest): Observable<AuthResponse> {
    return this.http
      .post<AuthResponse>(`${API_BASE_URL}/api/auth/login`, payload)
      .pipe(tap((res) => this.persistSession(res)));
  }

  deleteAccount(): Observable<void> {
    return this.http
      .delete<void>(`${API_BASE_URL}/api/auth/account`)
      .pipe(tap(() => this.clearSession()));
  }

  logout(notify = true): void {
    this.clearSession();
    if (notify) {
      this.toast.show(this.i18n.t('auth.loggedOutToast'), 'info');
    }
    this.router.navigateByUrl('/');
  }

  handleExpiredSession(): void {
    if (!this._session()) {
      return;
    }
    this.clearSession();
    this.toast.error(this.i18n.t('auth.sessionExpiredToast'));
    this.router.navigateByUrl('/login');
  }

  isSessionExpired(): boolean {
    const current = this._session();
    if (!current) {
      return false;
    }
    return Date.parse(current.expiresAtUtc) <= Date.now();
  }

  private persistSession(res: AuthResponse): void {
    const stored: StoredSession = {
      token: res.token,
      expiresAtUtc: res.expiresAtUtc,
      user: res.user
    };
    this._session.set(stored);
    try {
      localStorage.setItem(SESSION_KEY, JSON.stringify(stored));
    } catch {
      // Ignore storage failures in restricted browsing modes
    }
  }

  private clearSession(): void {
    this._session.set(null);
    try {
      localStorage.removeItem(SESSION_KEY);
    } catch {
      // Ignore storage failures
    }
  }

  private readInitialSession(): StoredSession | null {
    try {
      const raw = localStorage.getItem(SESSION_KEY);
      if (!raw) {
        return null;
      }
      const parsed = JSON.parse(raw) as StoredSession;
      if (!parsed.token || !parsed.expiresAtUtc || Date.parse(parsed.expiresAtUtc) <= Date.now()) {
        localStorage.removeItem(SESSION_KEY);
        return null;
      }
      return parsed;
    } catch {
      return null;
    }
  }
}
