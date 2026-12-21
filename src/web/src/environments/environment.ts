/**
 * Development environment configuration.
 * The API runs locally on http://127.0.0.1:5199 (see README run steps);
 * CORS on the API allows http://localhost:4200.
 */
export const environment = {
  name: 'development',
  apiBaseUrl: 'http://127.0.0.1:5199',
  sentryDsn: '',
};
