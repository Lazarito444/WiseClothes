/**
 * Meter snapshot returned by the API (server-enforced limits).
 */
export interface MeterSummary {
  scansUsedThisMonth: number;
  scansLimitPerMonth: number;
  closetItemCount: number;
  closetLimit: number;
  generationsUsedThisWeek: number;
  generationsLimitThisWeek: number;
  isPremium: boolean;
}
