import { NgFor, NgIf } from '@angular/common';
import { Component, OnInit, inject } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Router, RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
import { ApiService } from './core/api.service';
import { AuthService } from './core/auth.service';
import { SUPPORTED_LOCALES, Locale } from './core/i18n';
import { I18nService } from './core/i18n.service';

/**
 * Application shell: brand header, primary navigation (signed-in only),
 * locale switcher, and the routed page outlet.
 */
@Component({
  imports: [FormsModule, NgFor, NgIf, RouterLink, RouterLinkActive, RouterOutlet],
  selector: 'app-root',
  styles: [
    `
      .topbar {
        display: flex;
        flex-wrap: wrap;
        gap: 0.6rem 1rem;
        align-items: center;
        padding: 0.9rem 1.2rem;
        border-bottom: 1px solid #e3d9c8;
        background: #fffdf9;
        position: sticky;
        top: 0;
        z-index: 10;
      }
      .brand {
        font-family: Georgia, 'Times New Roman', serif;
        font-size: 1.35rem;
        font-weight: 700;
        letter-spacing: 0.02em;
        color: #3d2c1e;
        text-decoration: none;
      }
      nav {
        display: flex;
        flex-wrap: wrap;
        gap: 0.4rem;
        align-items: center;
      }
      nav a {
        padding: 0.4rem 0.75rem;
        border-radius: 999px;
        color: #5c4a33;
        text-decoration: none;
        font-weight: 600;
        font-size: 0.9rem;
      }
      nav a.active {
        background: #b3541e;
        color: #fff;
      }
      .spacer {
        flex: 1;
      }
      main {
        max-width: 1150px;
        margin: 0 auto;
        padding: 1.2rem;
      }
    `,
  ],
  template: `
    <header class="topbar">
      <a class="brand" routerLink="/closet">{{ i18n.t('appTitle') }}</a>
      <nav *ngIf="auth.isAuthenticated()">
        <a routerLink="/closet" routerLinkActive="active">{{ i18n.t('navCloset') }}</a>
        <a routerLink="/outfits" routerLinkActive="active">{{ i18n.t('navOutfits') }}</a>
        <a routerLink="/calendar" routerLinkActive="active">{{ i18n.t('navCalendar') }}</a>
        <a routerLink="/community" routerLinkActive="active">{{ i18n.t('navCommunity') }}</a>
        <a routerLink="/profile" routerLinkActive="active">{{ i18n.t('navProfile') }}</a>
      </nav>
      <span class="spacer"></span>
      <select [(ngModel)]="localeChoice" (ngModelChange)="switchLocale($event)" aria-label="Language">
        <option *ngFor="let option of locales" [value]="option">{{ option }}</option>
      </select>
      <button *ngIf="auth.isAuthenticated()" type="button" class="ghost" (click)="signOut()">{{ i18n.t('logout') }}</button>
    </header>
    <main>
      <router-outlet></router-outlet>
    </main>
  `,
})
export class App implements OnInit {
  /** Localization service. */
  public readonly i18n = inject(I18nService);

  /** Auth service. */
  public readonly auth = inject(AuthService);

  /** Supported locales. */
  public readonly locales = SUPPORTED_LOCALES;

  /** Locale select value. */
  public localeChoice: Locale = this.i18n.locale();

  /** API service (image cache cleanup on sign-out). */
  private readonly api = inject(ApiService);

  /** Router for sign-out navigation. */
  private readonly router = inject(Router);

  /**
   * Loads the profile (and syncs locale) when a session exists.
   */
  public ngOnInit(): void {
    if (this.auth.isAuthenticated()) {
      this.auth.loadProfile().subscribe({
        next: (profile) => {
          const locale = profile.locale === 'es' ? 'es' : profile.locale === 'pt-BR' ? 'pt-BR' : 'en-US';
          this.i18n.setLocale(locale);
          this.localeChoice = locale;
        },
        error: () => undefined,
      });
    }
  }

  /**
   * Switches the UI locale.
   * @param locale selected locale
   */
  public switchLocale(locale: Locale): void {
    this.i18n.setLocale(locale);
    this.localeChoice = locale;
  }

  /**
   * Signs out, clears image caches, and returns to /login.
   */
  public signOut(): void {
    this.api.clearImageCache();
    this.auth.logout().subscribe({
      complete: () => void this.router.navigate(['/login']),
      error: () => void this.router.navigate(['/login']),
    });
  }
}
