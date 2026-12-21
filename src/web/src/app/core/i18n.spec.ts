import { CODE_LABELS, STRINGS, SUPPORTED_LOCALES, normalizeLocale } from './i18n';

/**
 * Localization dictionary guarantees: every launch locale covers the same
 * UI keys and API-code labels, so switching languages never drops text.
 */
describe('i18n dictionaries', () => {
  /**
   * All locales expose identical UI keys.
   */
  it('keeps UI keys aligned across locales', () => {
    const expected = Object.keys(STRINGS['en-US']).sort();
    for (const locale of SUPPORTED_LOCALES) {
      expect(Object.keys(STRINGS[locale]).sort()).toEqual(expected);
    }
  });

  /**
   * All locales expose identical code labels (plus error codes).
   */
  it('keeps code labels aligned across locales', () => {
    const expected = Object.keys(CODE_LABELS['en-US']).sort();
    for (const locale of SUPPORTED_LOCALES) {
      expect(Object.keys(CODE_LABELS[locale]).sort()).toEqual(expected);
    }
  });

  /**
   * Locale normalization maps browser locales to launch locales.
   */
  it('normalizes browser locales', () => {
    expect(normalizeLocale('es-MX')).toBe('es');
    expect(normalizeLocale('pt-BR')).toBe('pt-BR');
    expect(normalizeLocale('fr-FR')).toBe('en-US');
    expect(normalizeLocale(null)).toBe('en-US');
  });
});
