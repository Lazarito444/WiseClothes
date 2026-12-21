import { NgFor, NgIf } from '@angular/common';
import { Component, OnInit, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, Router } from '@angular/router';
import { ApiService } from '../core/api.service';
import { WeatherCityDto } from '../core/api/api.models';
import { AuthService } from '../core/auth.service';
import { I18nService } from '../core/i18n.service';
import { SUPPORTED_LOCALES } from '../core/i18n';

/**
 * Common IANA zones offered as suggestions (any valid IANA id is accepted).
 */
const TIME_ZONES = [
  'America/New_York', 'America/Chicago', 'America/Denver', 'America/Los_Angeles',
  'America/Mexico_City', 'America/Monterrey', 'America/Sao_Paulo', 'America/Bogota',
  'America/Lima', 'America/Santiago', 'America/Argentina/Buenos_Aires', 'America/Toronto',
  'America/Vancouver', 'UTC',
];

/**
 * Profile & preferences: locale, time zone, weather city, units, size
 * system, meters, Premium status, and invite codes.
 */
@Component({
  selector: 'app-profile-page',
  imports: [FormsModule, NgFor, NgIf],
  styles: [
    `
      form {
        display: flex;
        flex-direction: column;
        gap: 0.8rem;
        max-width: 520px;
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
    <h1>{{ i18n.t('profileTitle') }}</h1>
    <p *ngIf="error()" class="error">{{ error() }}</p>
    <p *ngIf="message()" class="hint">{{ message() }}</p>

    <section class="card" *ngIf="auth.profile() as profile" style="margin-bottom:1rem">
      <div class="meters">
        <span class="chip">{{ i18n.t('metersScans') }}: {{ profile.meters.scansUsedThisMonth }}/{{ profile.meters.scansLimitPerMonth }}</span>
        <span class="chip">{{ i18n.t('metersCloset') }}: {{ profile.meters.closetItemCount }}/{{ profile.meters.closetLimit }}</span>
        <span class="chip" *ngIf="!profile.meters.isPremium">
          {{ i18n.t('metersGenerations') }}: {{ profile.meters.generationsUsedThisWeek }}/{{ profile.meters.generationsLimitThisWeek }}
        </span>
        <span class="chip" *ngIf="profile.meters.isPremium">{{ i18n.t('metersPremium') }}</span>
      </div>
      <p *ngIf="profile.meters.isPremium" class="hint">{{ i18n.t('premiumActive') }}</p>
      <button *ngIf="!profile.meters.isPremium" type="button" class="primary" (click)="goPremium()">
        {{ i18n.t('goPremium') }}
      </button>
      <button *ngIf="!profile.meters.isPremium" type="button" class="ghost" (click)="activatePremium()">
        {{ i18n.t('premiumActivate') }}
      </button>
      <div style="margin-top:0.8rem">
        <button type="button" (click)="createInvite()">{{ i18n.t('createInvite') }}</button>
        <p *ngIf="inviteCode()" class="hint">
          {{ i18n.t('inviteCreated') }} <strong>{{ inviteCode() }}</strong>
        </p>
      </div>
    </section>

    <form (ngSubmit)="save()" *ngIf="loaded()">
      <label>
        {{ i18n.t('displayName') }}
        <input name="displayName" [(ngModel)]="displayName" />
      </label>
      <label>
        {{ i18n.t('language') }}
        <select name="locale" [(ngModel)]="locale">
          <option *ngFor="let option of locales" [value]="option">{{ option }}</option>
        </select>
      </label>
      <label>
        {{ i18n.t('timeZone') }}
        <input name="timeZoneId" [(ngModel)]="timeZoneId" list="zones" />
        <datalist id="zones">
          <option *ngFor="let zone of zones" [value]="zone"></option>
        </datalist>
      </label>
      <label>
        {{ i18n.t('city') }}
        <select name="cityId" [(ngModel)]="cityId">
          <option value="">{{ i18n.t('noCity') }}</option>
          <option *ngFor="let city of cities()" [value]="city.id">{{ city.name }}, {{ city.countryCode }}</option>
        </select>
      </label>
      <label>
        {{ i18n.t('temperatureUnit') }}
        <select name="temperatureUnit" [(ngModel)]="temperatureUnit">
          <option value="Fahrenheit">°F</option>
          <option value="Celsius">°C</option>
        </select>
      </label>
      <label>
        {{ i18n.t('sizeSystem') }}
        <select name="sizeSystem" [(ngModel)]="sizeSystem">
          <option *ngFor="let option of sizeSystems" [value]="option">{{ i18n.codeLabel(option) }}</option>
        </select>
      </label>
      <button type="submit" class="primary">{{ i18n.t('save') }}</button>
    </form>

    <section class="card" style="margin-top:1rem; max-width:520px">
      <h2>{{ i18n.t('privacyTitle') }}</h2>
      <button type="button" (click)="exportData()">{{ i18n.t('exportData') }}</button>
      <p class="hint" style="margin-top:0.8rem">{{ i18n.t('deleteAccountHint') }}</p>
      <label style="display:block; font-weight:600; font-size:0.9rem">
        {{ i18n.t('confirmPassword') }}
        <input type="password" [(ngModel)]="deletePassword" name="deletePassword" />
      </label>
      <button type="button" class="danger" (click)="deleteAccount()" [disabled]="!deletePassword">
        {{ i18n.t('deleteAccount') }}
      </button>
    </section>
  `,
})
export class ProfilePage implements OnInit {
  /** Localization service. */
  public readonly i18n = inject(I18nService);

  /** Auth service (profile signal). */
  public readonly auth = inject(AuthService);

  /** Supported locales. */
  public readonly locales = SUPPORTED_LOCALES;

  /** Suggested time zones. */
  public readonly zones = TIME_ZONES;

  /** Size-system options. */
  public readonly sizeSystems = ['US', 'MX', 'BR', 'EU', 'UK', 'International'];

  /** Weather cities. */
  public readonly cities = signal<WeatherCityDto[]>([]);

  /** Whether form values were loaded from the profile. */
  public readonly loaded = signal(false);

  /** Last created invite code. */
  public readonly inviteCode = signal<string | null>(null);

  /** Localized error text. */
  public readonly error = signal<string | null>(null);

  /** Informational message. */
  public readonly message = signal<string | null>(null);

  /** Display name field. */
  public displayName = '';

  /** Locale field. */
  public locale: string = this.i18n.locale();

  /** Time zone field. */
  public timeZoneId = 'UTC';

  /** City field. */
  public cityId = '';

  /** Temperature unit field. */
  public temperatureUnit = 'Fahrenheit';

  /** Size system field. */
  public sizeSystem = 'US';

  /** API service. */
  private readonly api = inject(ApiService);

  /** Activated route (Stripe checkout return params). */
  private readonly route = inject(ActivatedRoute);

  /** Router (post-deletion redirect). */
  private readonly router = inject(Router);

  /**
   * Loads profile + cities and initializes the form.
   */
  public ngOnInit(): void {
    if (this.route.snapshot.queryParamMap.get('checkout') === 'success') {
      this.message.set(this.i18n.t('premiumActive'));
    }

    this.auth.loadProfile().subscribe({
      next: (profile) => {
        this.displayName = profile.displayName;
        this.locale = profile.locale;
        this.timeZoneId = profile.timeZoneId;
        this.cityId = profile.preferredCityId ?? '';
        this.temperatureUnit = profile.temperatureUnit;
        this.sizeSystem = profile.defaultSizeSystem;
        this.loaded.set(true);
      },
      error: (err: unknown) => this.error.set(this.api.errorMessage(err, this.i18n.labels())),
    });
    this.api.listCities().subscribe({ next: (cities) => this.cities.set(cities), error: () => undefined });
  }

  /**
   * Saves profile preferences and refreshes the session profile.
   */
  public save(): void {
    this.error.set(null);
    this.message.set(null);
    this.api
      .updateProfile({
        displayName: this.displayName.trim() || null,
        locale: this.locale,
        timeZoneId: this.timeZoneId.trim(),
        preferredCityId: this.cityId,
        temperatureUnit: this.temperatureUnit,
        defaultSizeSystem: this.sizeSystem,
      })
      .subscribe({
        next: (profile) => {
          this.auth.profile.set(profile);
          this.i18n.setLocale(profile.locale === 'es' ? 'es' : profile.locale === 'pt-BR' ? 'pt-BR' : 'en-US');
          this.message.set(this.i18n.t('save'));
        },
        error: (err: unknown) => this.error.set(this.api.errorMessage(err, this.i18n.labels())),
      });
  }

  /** Password typed to confirm account deletion. */
  public deletePassword = '';

  /**
   * Downloads the account export as a JSON file.
   */
  public exportData(): void {
    this.error.set(null);
    this.api.exportAccount().subscribe({
      next: (blob) => {
        const url = URL.createObjectURL(blob);
        const anchor = document.createElement('a');
        anchor.href = url;
        anchor.download = 'wiseclothes-export.json';
        anchor.click();
        URL.revokeObjectURL(url);
      },
      error: (err: unknown) => this.error.set(this.api.errorMessage(err, this.i18n.labels())),
    });
  }

  /**
   * Deletes the account after password confirmation, then signs out.
   */
  public deleteAccount(): void {
    this.error.set(null);
    const confirmed = window.confirm(this.i18n.t('deleteAccountHint'));
    if (!confirmed) {
      return;
    }

    this.api.deleteAccount(this.deletePassword).subscribe({
      next: () => {
        this.deletePassword = '';
        this.api.clearImageCache();
        this.auth.logout().subscribe({ complete: () => undefined, error: () => undefined });
        void this.router.navigate(['/login']);
      },
      error: (err: unknown) => this.error.set(this.api.errorMessage(err, this.i18n.labels())),
    });
  }

  /**
   * Starts Stripe Checkout and redirects to the hosted payment page.
   * Premium is granted by the signature-verified webhook, not the redirect.
   */
  public goPremium(): void {
    this.error.set(null);
    this.api.createPremiumCheckout().subscribe({
      next: (session) => {
        window.location.assign(session.url);
      },
      error: (err: unknown) => this.error.set(this.api.errorMessage(err, this.i18n.labels())),
    });
  }

  /**
   * Activates the Development-only Premium pass.
   */
  public activatePremium(): void {
    this.error.set(null);
    this.api.activatePremiumDev().subscribe({
      next: (profile) => {
        this.auth.profile.set(profile);
        this.message.set(this.i18n.t('premiumActive'));
      },
      error: (err: unknown) => this.error.set(this.api.errorMessage(err, this.i18n.labels())),
    });
  }

  /**
   * Creates an invite code and displays it once.
   */
  public createInvite(): void {
    this.error.set(null);
    this.api.createInviteCode().subscribe({
      next: (created) => this.inviteCode.set(created.code),
      error: (err: unknown) => this.error.set(this.api.errorMessage(err, this.i18n.labels())),
    });
  }
}
