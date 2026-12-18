import { Injectable, computed, inject, signal } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Router } from '@angular/router';
import { tap } from 'rxjs/operators';
import { AuthResponse } from '../models/api.models';

const SESSION_KEY = 'bizpilot_session';

@Injectable({ providedIn: 'root' })
export class AuthService {
  private readonly http = inject(HttpClient);
  private readonly router = inject(Router);

  private readonly _session = signal<AuthResponse | null>(this.loadSession());

  readonly session = this._session.asReadonly();
  readonly isAuthenticated = computed(() => !!this._session()?.accessToken);
  readonly user = computed(() => this._session()?.user ?? null);
  readonly activeWorkspace = computed(() => this._session()?.activeWorkspace ?? null);
  readonly workspaces = computed(() => this._session()?.workspaces ?? []);

  get accessToken(): string | null {
    return this._session()?.accessToken ?? null;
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

  switchWorkspace(workspaceId: string) {
    return this.http.post<AuthResponse>(`/api/v1/auth/switch-workspace/${workspaceId}`, {}).pipe(
      tap((res) => this.saveSession(res))
    );
  }

  logout() {
    this._session.set(null);
    sessionStorage.removeItem(SESSION_KEY);
    this.router.navigate(['/login']);
  }

  private saveSession(res: AuthResponse) {
    this._session.set(res);
    sessionStorage.setItem(SESSION_KEY, JSON.stringify(res));
  }

  private loadSession(): AuthResponse | null {
    try {
      const raw = sessionStorage.getItem(SESSION_KEY);
      return raw ? (JSON.parse(raw) as AuthResponse) : null;
    } catch {
      return null;
    }
  }
}
