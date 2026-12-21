import type { Locale } from './locale';

/**
 * Normalizes a browser/profile locale to a supported locale.
 * @param value raw locale value
 * @returns supported locale
 */
export function normalizeLocale(value: string | null | undefined): Locale {
  if (!value) {
    return 'en-US';
  }
  const lower = value.toLowerCase();
  if (lower.startsWith('es')) {
    return 'es';
  }
  if (lower.startsWith('pt')) {
    return 'pt-BR';
  }
  return 'en-US';
}
