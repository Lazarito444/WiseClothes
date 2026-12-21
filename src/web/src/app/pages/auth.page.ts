import { NgFor, NgIf } from '@angular/common';
import { Component, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Router } from '@angular/router';
import { ApiService } from '../core/api.service';
import { AuthService } from '../core/auth.service';
import { I18nService } from '../core/i18n.service';
import { SUPPORTED_LOCALES } from '../core/i18n';

/**
 * Sign-in / registration page. Registration sends the browser time zone and
 * selected locale so meter windows are correct from the first call.
 */
@Component({
  selector: 'app-auth-page',
  imports: [FormsModule, NgFor, NgIf],
  styles: [
    `
      .wrap {
        max-width: 430px;
        margin: 3rem auto;
      }
      form {
        display: flex;
        flex-direction: column;
        gap: 0.8rem;
      }
      label {
        display: flex;
        flex-direction: column;
        gap: 0.3rem;
        font-weight: 600;
        font-size: 0.9rem;
      }
    `,
  ],
  template: `
    <div class="wrap card">
      <h1>{{ i18n.t('appTitle') }}</h1>
      <p class="hint">{{ i18n.t('demoHint') }}</p>
      <form (ngSubmit)="submit()">
        <label *ngIf="mode() === 'register'">
          {{ i18n.t('displayName') }}
          <input name="displayName" [(ngModel)]="displayName" required />
        </label>
        <label>
          {{ i18n.t('email') }}
          <input name="email" type="email" [(ngModel)]="email" required />
        </label>
        <label>
          {{ i18n.t('password') }}
          <input name="password" type="password" [(ngModel)]="password" required minlength="8" />
        </label>
        <label *ngIf="mode() === 'register'">
          {{ i18n.t('inviteCodeOptional') }}
          <input name="inviteCode" [(ngModel)]="inviteCode" />
        </label>
        <label *ngIf="mode() === 'register'">
          {{ i18n.t('language') }}
          <select name="locale" [(ngModel)]="locale">
            <option *ngFor="let option of locales" [value]="option">{{ option }}</option>
          </select>
        </label>
        <p *ngIf="error()" class="error">{{ error() }}</p>
        <button type="submit" class="primary" [disabled]="busy()">
          {{ busy() ? '…' : mode() === 'register' ? i18n.t('register') : i18n.t('login') }}
        </button>
      </form>
      <button type="button" class="ghost" (click)="toggleMode()">
        {{ mode() === 'register' ? i18n.t('haveAccount') : i18n.t('noAccount') }}
      </button>
      <div *ngIf="mode() === 'login'" style="margin-top:0.8rem">
        <button type="button" class="ghost" (click)="toggleForgot()">{{ i18n.t('forgotPassword') }}</button>
        <div *ngIf="forgotOpen()">
          <label style="display:flex; flex-direction:column; gap:0.3rem; font-weight:600; font-size:0.9rem">
            {{ i18n.t('email') }}
            <input name="forgotEmail" type="email" [(ngModel)]="forgotEmail" />
          </label>
          <button type="button" (click)="sendForgot()">{{ i18n.t('sendResetLink') }}</button>
          <p *ngIf="forgotSent()" class="hint">{{ i18n.t('forgotSent') }}</p>
        </div>
      </div>
    </div>
  `,
})
export class AuthPage {
  /** Localization service. */
  public readonly i18n = inject(I18nService);

  /** Supported locales. */
  public readonly locales = SUPPORTED_LOCALES;

  /** Current mode. */
  public readonly mode = signal<'login' | 'register'>('login');

  /** Busy flag while submitting. */
  public readonly busy = signal(false);

  /** Whether the forgot-password form is open. */
  public readonly forgotOpen = signal(false);

  /** Whether the reset email request was sent. */
  public readonly forgotSent = signal(false);

  /** Email used for the forgot-password request. */
  public forgotEmail = '';

  /** Localized error text. */
  public readonly error = signal<string | null>(null);

  /** Email field. */
  public email = '';

  /** Password field. */
  public password = '';

  /** Display name field. */
  public displayName = '';

  /** Invite code field. */
  public inviteCode = '';

  /** Locale field. */
  public locale: string = this.i18n.locale();

  /** Auth service. */
  private readonly auth = inject(AuthService);

  /** API service (error localization). */
  private readonly api = inject(ApiService);

  /** Router for post-login navigation. */
  private readonly router = inject(Router);

  /**
   * Opens/closes the forgot-password form.
   */
  public toggleForgot(): void {
    this.forgotOpen.set(!this.forgotOpen());
    this.forgotSent.set(false);
  }

  /**
   * Requests a reset email; the UI stays generic (no account enumeration).
   */
  public sendForgot(): void {
    this.error.set(null);
    this.api.forgotPassword(this.forgotEmail.trim()).subscribe({
      next: () => this.forgotSent.set(true),
      error: (err: unknown) => this.error.set(this.api.errorMessage(err, this.i18n.labels())),
    });
  }

  /**
   * Switches between sign-in and registration.
   */
  public toggleMode(): void {
    this.mode.set(this.mode() === 'login' ? 'register' : 'login');
    this.error.set(null);
  }

  /**
   * Submits the form in the current mode.
   */
  public submit(): void {
    this.busy.set(true);
    this.error.set(null);
    const fail = (err: unknown): void => {
      this.busy.set(false);
      this.error.set(this.api.errorMessage(err, this.i18n.labels()));
    };
    if (this.mode() === 'register') {
      this.auth
        .register({
          email: this.email.trim(),
          password: this.password,
          displayName: this.displayName.trim(),
          locale: this.locale,
          timeZoneId: Intl.DateTimeFormat().resolvedOptions().timeZone,
          inviteCode: this.inviteCode.trim() || null,
        })
        .subscribe({ next: () => this.succeed(), error: fail });
    } else {
      this.auth.login(this.email.trim(), this.password).subscribe({ next: () => this.succeed(), error: fail });
    }
  }

  /**
   * Navigates to the closet after a successful auth.
   */
  private succeed(): void {
    this.busy.set(false);
    void this.router.navigate(['/closet']);
  }
}
