import { Injectable, computed, inject, signal } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Router } from '@angular/router';
import { Observable, throwError } from 'rxjs';
import { catchError, finalize, shareReplay, tap } from 'rxjs/operators';
import { AuthResponse } from '../models/api.models';

const SESSION_KEY = 'bizpilot_session';

@Injectable({ providedIn: 'root' })
export class AuthService {
  private readonly http = inject(HttpClient);
  private readonly router = inject(Router);

  private readonly _session = signal<AuthResponse | null>(this.loadSession());
  private refreshInFlight$: Observable<AuthResponse> | null = null;

  readonly session = this._session.asReadonly();
  readonly isAuthenticated = computed(() => !!this._session()?.accessToken);
  readonly user = computed(() => this._session()?.user ?? null);
  readonly activeWorkspace = computed(() => this._session()?.activeWorkspace ?? null);
  readonly workspaces = computed(() => this._session()?.workspaces ?? []);

  get accessToken(): string | null {
    return this._session()?.accessToken ?? null;
  }

  get refreshToken(): string | null {
    return this._session()?.refreshToken ?? null;
  }

  hasPermission(code: string): boolean {
    const s = this._session();
    if (!s) return false;
    return s.user.isPlatformSuperAdmin || s.activeWorkspace.permissions.includes(code);
  }

  login(email: string, password: string) {
    return this.http.post<AuthResponse>('/api/v1/auth/login', { email, password }).pipe(
      tap((res) => this.saveSession(res))
    );
  }

  register(fullName: string, email: string, password: string, workspaceName: string, businessType = 'F-Commerce') {
    return this.http.post<AuthResponse>('/api/v1/auth/register', {
      fullName, email, password, workspaceName, businessType
    }).pipe(
      tap((res) => this.saveSession(res))
    );
  }

  refreshAccessToken(): Observable<AuthResponse> {
    if (this.refreshInFlight$) {
      return this.refreshInFlight$;
    }

    const current = this._session();
    if (!current?.refreshToken) {
      this.logout();
      return throwError(() => new Error('No refresh token available'));
    }

    this.refreshInFlight$ = this.http
      .post<AuthResponse>('/api/v1/auth/refresh', {
        refreshToken: current.refreshToken,
        workspaceId: current.activeWorkspace?.id ?? null
      })
      .pipe(
        tap((res) => this.saveSession(res)),
        catchError((err) => {
          this.logout();
          return throwError(() => err);
        }),
        finalize(() => {
          this.refreshInFlight$ = null;
        }),
        shareReplay(1)
      );

    return this.refreshInFlight$;
  }

  switchWorkspace(workspaceId: string) {
    return this.http.post<AuthResponse>(`/api/v1/auth/switch-workspace/${workspaceId}`, {}).pipe(
      tap((res) => this.saveSession(res))
    );
  }

  logout() {
    this._session.set(null);
    this.refreshInFlight$ = null;
    localStorage.removeItem(SESSION_KEY);
    sessionStorage.removeItem(SESSION_KEY);
    this.router.navigate(['/login']);
  }

  private saveSession(res: AuthResponse) {
    this._session.set(res);
    localStorage.setItem(SESSION_KEY, JSON.stringify(res));
    sessionStorage.removeItem(SESSION_KEY);
  }

  private loadSession(): AuthResponse | null {
    try {
      const raw = localStorage.getItem(SESSION_KEY) ?? sessionStorage.getItem(SESSION_KEY);
      if (!raw) return null;
      const parsed = JSON.parse(raw) as AuthResponse;
      if (!localStorage.getItem(SESSION_KEY)) {
        localStorage.setItem(SESSION_KEY, raw);
        sessionStorage.removeItem(SESSION_KEY);
      }
      return parsed;
    } catch {
      return null;
    }
  }
}
