import { ErrorHandler, Injectable } from '@angular/core';
import * as Sentry from '@sentry/angular';
import { environment } from '../../environments/environment';

/**
 * Whether crash reporting is configured (Sentry DSN present).
 */
export const crashReportingEnabled = (): boolean => environment.sentryDsn.length > 0;

/**
 * Initializes Sentry when a DSN is configured; a no-op otherwise, so local
 * development never sends anything.
 */
export function initCrashReporting(): void {
  if (!crashReportingEnabled()) {
    return;
  }

  Sentry.init({
    dsn: environment.sentryDsn,
    environment: environment.name,
    tracesSampleRate: 0.1,
  });
}

/**
 * Global Angular error handler: always logs, and forwards to Sentry when
 * crash reporting is enabled.
 */
@Injectable()
export class GlobalErrorHandler implements ErrorHandler {
  /**
   * Handles one uncaught error.
   * @param error the thrown value
   */
  public handleError(error: unknown): void {
    console.error(error);
    if (crashReportingEnabled()) {
      Sentry.captureException(error);
    }
  }
}
