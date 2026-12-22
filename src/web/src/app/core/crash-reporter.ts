import { ErrorHandler, Injectable } from '@angular/core';
import { environment } from '../../environments/environment';

/**
 * Whether crash reporting is configured (Sentry DSN present).
 */
export const crashReportingEnabled = (): boolean => environment.sentryDsn.length > 0;

/**
 * Initializes Sentry when a DSN is configured; a no-op otherwise, so local
 * development never sends anything. The SDK is loaded lazily so it stays out
 * of the initial bundle when crash reporting is off.
 */
export async function initCrashReporting(): Promise<void> {
  if (!crashReportingEnabled()) {
    return;
  }

  const Sentry = await import('@sentry/angular');
  Sentry.init({
    dsn: environment.sentryDsn,
    environment: environment.name,
    tracesSampleRate: 0.1,
  });
}

/**
 * Global Angular error handler: always logs, and forwards to Sentry (lazily
 * loaded) when crash reporting is enabled.
 */
@Injectable()
export class GlobalErrorHandler implements ErrorHandler {
  /**
   * Handles one uncaught error.
   * @param error the thrown value
   */
  public handleError(error: unknown): void {
    console.error(error);
    if (!crashReportingEnabled()) {
      return;
    }

    void import('@sentry/angular')
      .then((Sentry) => Sentry.captureException(error))
      .catch(() => undefined);
  }
}
