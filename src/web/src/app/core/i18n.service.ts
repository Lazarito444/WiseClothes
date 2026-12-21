import { Injectable, signal } from '@angular/core';
import { CODE_LABELS, Locale, STRINGS, normalizeLocale } from './i18n';

/**
 * Locale state for the signed-in UI. The API stores the locale on the
 * profile; clients localize language-neutral codes with these dictionaries.
 */
@Injectable({ providedIn: 'root' })
export class I18nService {
  /** Active locale. */
  public readonly locale = signal<Locale>(
    normalizeLocale(localStorage.getItem('wc.locale') ?? navigator.language),
  );

  /**
   * Translates a UI string key.
   * @param key dictionary key
   * @returns localized text (or the key when missing)
   */
  public t(key: string): string {
    return STRINGS[this.locale()][key] ?? STRINGS['en-US'][key] ?? key;
  }

  /**
   * Translates a language-neutral API code (categories, colors, errors...).
   * @param code API code
   * @returns localized label (or the raw code when missing)
   */
  public codeLabel(code: string): string {
    return CODE_LABELS[this.locale()][code] ?? CODE_LABELS['en-US'][code] ?? code;
  }

  /**
   * The active code-label dictionary (for error mapping helpers).
   * @returns dictionary for the active locale
   */
  public labels(): Record<string, string> {
    return CODE_LABELS[this.locale()];
  }

  /**
   * Switches the active locale and persists it locally.
   * @param locale new locale
   */
  public setLocale(locale: Locale): void {
    this.locale.set(locale);
    localStorage.setItem('wc.locale', locale);
  }
}
