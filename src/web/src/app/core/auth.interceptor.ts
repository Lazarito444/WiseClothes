import { HttpErrorResponse, HttpEvent, HttpHandlerFn, HttpInterceptorFn, HttpRequest } from '@angular/common/http';
import { inject } from '@angular/core';
import { Observable, catchError, from, lastValueFrom, switchMap, throwError } from 'rxjs';
import { AuthService } from './auth.service';

let refreshInFlight: Promise<unknown> | null = null;

/**
 * Attaches the bearer token and transparently refreshes it once on a 401,
 * queueing concurrent refreshes behind a single rotation.
 * @param request outgoing request
 * @param next next handler in the chain
 * @returns response stream
 */
export const authInterceptor: HttpInterceptorFn = (
  request: HttpRequest<unknown>,
  next: HttpHandlerFn,
): Observable<HttpEvent<unknown>> => {
  const auth = inject(AuthService);
  const skip = request.headers.has('X-Skip-Auth');
  const token = auth.accessToken();
  const outgoing = skip || !token
    ? request
    : request.clone({ setHeaders: { Authorization: `Bearer ${token}` } });

  return next(outgoing).pipe(
    catchError((error: unknown) => {
      if (skip || !(error instanceof HttpErrorResponse) || error.status !== 401) {
        return throwError(() => error);
      }

      if (!refreshInFlight) {
        refreshInFlight = lastValueFrom(auth.refresh())
          .catch((refreshError: unknown) => {
            throw refreshError;
          })
          .finally(() => {
            refreshInFlight = null;
          });
      }

      return from(refreshInFlight).pipe(
        switchMap(() => {
          const fresh = auth.accessToken();
          const retry = fresh
            ? request.clone({ setHeaders: { Authorization: `Bearer ${fresh}` } })
            : request;
          return next(retry);
        }),
        catchError((retryError: unknown) => throwError(() => retryError)),
      );
    }),
  );
};
