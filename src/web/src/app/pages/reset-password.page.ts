import { NgIf } from '@angular/common';
import { Component, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { ApiService } from '../core/api.service';
import { I18nService } from '../core/i18n.service';

/**
 * Landing page for the emailed reset link (/reset-password?token=...).
 * Submitting sets the new password and revokes every session server-side.
 */
@Component({
  selector: 'app-reset-password-page',
  imports: [FormsModule, NgIf, RouterLink],
  template: `
    <div class="card" style="max-width:430px; margin:3rem auto">
      <h1>{{ i18n.t('resetPasswordTitle') }}</h1>
      <form (ngSubmit)="submit()" *ngIf="!done()">
        <label style="display:flex; flex-direction:column; gap:0.3rem; font-weight:600; font-size:0.9rem">
          {{ i18n.t('newPassword') }}
          <input name="password" type="password" [(ngModel)]="password" minlength="8" required />
        </label>
        <label style="display:flex; flex-direction:column; gap:0.3rem; font-weight:600; font-size:0.9rem; margin-top:0.8rem">
          {{ i18n.t('confirmPassword') }}
          <input name="confirm" type="password" [(ngModel)]="confirm" required />
        </label>
        <p *ngIf="error()" class="error">{{ error() }}</p>
        <button type="submit" class="primary" style="margin-top:0.9rem">{{ i18n.t('save') }}</button>
      </form>
      <p *ngIf="done()">{{ i18n.t('resetPasswordDone') }}</p>
      <p *ngIf="done()"><a routerLink="/login">{{ i18n.t('login') }}</a></p>
    </div>
  `,
})
export class ResetPasswordPage {
  /** Localization service. */
  public readonly i18n = inject(I18nService);

  /** Whether the reset completed. */
  public readonly done = signal(false);

  /** Localized error text. */
  public readonly error = signal<string | null>(null);

  /** New password field. */
  public password = '';

  /** Confirmation field. */
  public confirm = '';

  /** API service. */
  private readonly api = inject(ApiService);

  /** Activated route (token query param). */
  private readonly route = inject(ActivatedRoute);

  /** Router (back to sign-in). */
  private readonly router = inject(Router);

  /**
   * Validates the form and submits the reset.
   */
  public submit(): void {
    this.error.set(null);
    const token = this.route.snapshot.queryParamMap.get('token');
    if (!token) {
      this.error.set(this.i18n.codeLabel('invalid_action_token'));
      return;
    }

    if (this.password.length < 8) {
      this.error.set(this.i18n.codeLabel('weak_password'));
      return;
    }

    if (this.password !== this.confirm) {
      this.error.set(this.i18n.codeLabel('validation_failed'));
      return;
    }

    this.api.resetPassword(token, this.password).subscribe({
      next: () => {
        this.done.set(true);
        setTimeout(() => void this.router.navigate(['/login']), 2500);
      },
      error: (err: unknown) => this.error.set(this.api.errorMessage(err, this.i18n.labels())),
    });
  }
}
