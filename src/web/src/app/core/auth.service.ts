import { HttpClient } from '@angular/common/http';
import { Injectable, inject, signal } from '@angular/core';
import { Observable, map, tap } from 'rxjs';
import { AuthResponse, UserProfile } from './api/api.models';
import { environment } from '../../environments/environment';

/**
 * Stores the session (access + refresh tokens) and the current profile.
 * Access tokens live 15 minutes; refresh rotates on every use.
 */
@Injectable({ providedIn: 'root' })
export class AuthService {
  /** HTTP client. */
  private readonly http = inject(HttpClient);

  /** Current access token, if signed in. */
  public readonly accessToken = signal<string | null>(localStorage.getItem('wc.accessToken'));

  /** Current refresh token, if signed in. */
  public readonly refreshToken = signal<string | null>(localStorage.getItem('wc.refreshToken'));

  /** Current profile, when loaded. */
  public readonly profile = signal<UserProfile | null>(null);

  /**
   * Whether a usable session exists.
   * @returns true when an access token is present
   */
  public isAuthenticated(): boolean {
    return this.accessToken() !== null;
  }

  /**
   * Registers a new account.
   * @param body registration payload
   * @returns the auth response
   */
  public register(body: Record<string, unknown>): Observable<AuthResponse> {
    return this.http
      .post<AuthResponse>(`${environment.apiBaseUrl}/api/v1/auth/register`, body)
      .pipe(tap((response) => this.storeSession(response)));
  }

  /**
   * Signs in with email and password.
   * @param email email address
   * @param password password
   * @returns the auth response
   */
  public login(email: string, password: string): Observable<AuthResponse> {
    return this.http
      .post<AuthResponse>(`${environment.apiBaseUrl}/api/v1/auth/login`, { email, password })
      .pipe(tap((response) => this.storeSession(response)));
  }

  /**
   * Rotates the refresh token and stores the fresh pair.
   * @returns the new auth response
   */
  public refresh(): Observable<AuthResponse> {
    const current = this.refreshToken();
    return this.http
      .post<AuthResponse>(
        `${environment.apiBaseUrl}/api/v1/auth/refresh`,
        { refreshToken: current ?? '' },
        { headers: { 'X-Skip-Auth': '1' } },
      )
      .pipe(tap((response) => this.storeSession(response)));
  }

  /**
   * Revokes the refresh token and clears the local session.
   * @returns completion when done (errors are swallowed)
   */
  public logout(): Observable<unknown> {
    const current = this.refreshToken();
    this.clearSession();
    if (!current) {
      return new Observable<unknown>((subscriber) => {
        subscriber.next(null);
        subscriber.complete();
      });
    }

    return this.http
      .post(
        `${environment.apiBaseUrl}/api/v1/auth/logout`,
        { refreshToken: current },
        { headers: { 'X-Skip-Auth': '1' } },
      )
      .pipe(map(() => null));
  }

  /**
   * Loads the current profile (with meters).
   * @returns the profile
   */
  public loadProfile(): Observable<UserProfile> {
    return this.http
      .get<UserProfile>(`${environment.apiBaseUrl}/api/v1/me`)
      .pipe(tap((profile) => this.profile.set(profile)));
  }

  /**
   * Stores an auth response into signals and local storage.
   * @param response token pair + profile
   */
  private storeSession(response: AuthResponse): void {
    this.accessToken.set(response.accessToken);
    this.refreshToken.set(response.refreshToken);
    this.profile.set(response.user);
    localStorage.setItem('wc.accessToken', response.accessToken);
    localStorage.setItem('wc.refreshToken', response.refreshToken);
    localStorage.setItem('wc.locale', response.user.locale);
  }

  /**
   * Clears all local session state.
   */
  private clearSession(): void {
    this.accessToken.set(null);
    this.refreshToken.set(null);
    this.profile.set(null);
    localStorage.removeItem('wc.accessToken');
    localStorage.removeItem('wc.refreshToken');
  }
}
