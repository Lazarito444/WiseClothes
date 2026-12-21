import { MeterSummary } from './meter-summary';
/**
 * Public user profile.
 */
export interface UserProfile {
  id: string;
  email: string;
  displayName: string;
  locale: string;
  timeZoneId: string;
  preferredCityId: string | null;
  temperatureUnit: string;
  defaultSizeSystem: string;
  subscriptionTier: string;
  premiumExpiresAtUtc: string | null;
  meters: MeterSummary;
}
