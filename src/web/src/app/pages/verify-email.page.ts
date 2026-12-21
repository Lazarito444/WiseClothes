import { NgIf } from '@angular/common';
import { Component, OnInit, inject, signal } from '@angular/core';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { ApiService } from '../core/api.service';
import { I18nService } from '../core/i18n.service';

/**
 * Landing page for the emailed verification link
 * (/verify-email?token=...). Calls the API once and reports the result.
 */
@Component({
  selector: 'app-verify-email-page',
  imports: [NgIf, RouterLink],
  template: `
    <div class="card" style="max-width:430px; margin:3rem auto">
      <h1>{{ i18n.t('verifyEmailTitle') }}</h1>
      <p *ngIf="state() === 'pending'">{{ i18n.t('verifyEmailPending') }}</p>
      <p *ngIf="state() === 'done'">{{ i18n.t('verifyEmailDone') }}</p>
      <p *ngIf="state() === 'error'" class="error">{{ error() }}</p>
      <a routerLink="/login">← {{ i18n.t('login') }}</a>
    </div>
  `,
})
export class VerifyEmailPage implements OnInit {
  /** Localization service. */
  public readonly i18n = inject(I18nService);

  /** Page state. */
  public readonly state = signal<'pending' | 'done' | 'error'>('pending');

  /** Localized error text. */
  public readonly error = signal<string | null>(null);

  /** API service. */
  private readonly api = inject(ApiService);

  /** Activated route (token query param). */
  private readonly route = inject(ActivatedRoute);

  /**
   * Verifies the token from the query string on init.
   */
  public ngOnInit(): void {
    const token = this.route.snapshot.queryParamMap.get('token');
    if (!token) {
      this.state.set('error');
      this.error.set(this.i18n.codeLabel('invalid_action_token'));
      return;
    }

    this.api.verifyEmail(token).subscribe({
      next: () => this.state.set('done'),
      error: (err: unknown) => {
        this.state.set('error');
        this.error.set(this.api.errorMessage(err, this.i18n.labels()));
      },
    });
  }
}
