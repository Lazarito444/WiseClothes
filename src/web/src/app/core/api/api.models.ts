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

/**
 * Token pair returned by auth endpoints.
 */
export interface AuthResponse {
  accessToken: string;
  refreshToken: string;
  expiresAtUtc: string;
  user: UserProfile;
}

/**
 * One stored image of a closet item.
 */
export interface ItemImageDto {
  id: string;
  role: string;
  url: string;
  width: number | null;
  height: number | null;
}

/**
 * Closet item with tags and image URLs.
 */
export interface ClosetItemDto {
  id: string;
  category: string;
  color: string;
  pattern: string;
  season: string;
  occasions: string[];
  fit: string;
  sizeLabel: string | null;
  sizeSystem: string;
  brand: string | null;
  notes: string | null;
  hasUnconfirmedTags: boolean;
  images: ItemImageDto[];
  createdAtUtc: string;
}

/**
 * Tag set submitted on confirm/correct or manual creation.
 */
export interface ItemTagsRequest {
  category: string;
  color: string;
  pattern: string;
  season: string;
  occasions: string[];
  fit: string;
  sizeLabel?: string | null;
  sizeSystem: string;
  brand?: string | null;
  notes?: string | null;
}

/**
 * Accepted scan response.
 */
export interface ScanCreatedResponse {
  scanJobId: string;
  closetItemId: string;
  status: string;
}

/**
 * Scan polling response.
 */
export interface ScanStatusResponse {
  scanJobId: string;
  status: string;
  errorCode: string | null;
  item: ClosetItemDto | null;
}

/**
 * One item inside an outfit.
 */
export interface OutfitItemDto {
  outfitItemId: string;
  closetItemId: string;
  slot: string;
  category: string;
  color: string;
  cutoutUrl: string | null;
  thumbnailUrl: string | null;
  hasUnconfirmedTags: boolean;
}

/**
 * Outfit with items and optional weather snapshot.
 */
export interface OutfitDto {
  id: string;
  title: string | null;
  source: string;
  occasion: string;
  season: string;
  weatherCityId: string | null;
  weatherDate: string | null;
  weatherTempMaxC: number | null;
  weatherCondition: string | null;
  items: OutfitItemDto[];
  createdAtUtc: string;
}

/**
 * Manual outfit selection entry.
 */
export interface OutfitItemSelection {
  closetItemId: string;
  slot: string;
}

/**
 * Generation result with meters after counting.
 */
export interface GenerateOutfitsResponse {
  outfits: OutfitDto[];
  weather: WeatherForecastDto | null;
  meters: MeterSummary;
}

/**
 * Weather forecast for a city and date (temperatures in Celsius).
 */
export interface WeatherForecastDto {
  cityId: string;
  date: string;
  tempMaxC: number;
  tempMinC: number;
  conditionCode: string;
  source: string;
}

/**
 * Selectable weather city.
 */
export interface WeatherCityDto {
  id: string;
  name: string;
  countryCode: string;
  latitude: number;
  longitude: number;
  timeZoneId: string;
}

/**
 * Calendar entry with its outfit.
 */
export interface CalendarEntryDto {
  id: string;
  date: string;
  kind: string;
  notes: string | null;
  weatherCityId: string | null;
  weatherTempMaxC: number | null;
  weatherCondition: string | null;
  outfit: OutfitDto;
}

/**
 * Community feed post.
 */
export interface CommunityPostDto {
  id: string;
  authorUserId: string;
  authorDisplayName: string;
  caption: string | null;
  outfit: OutfitDto;
  likeCount: number;
}

/**
 * Toggle like/save result.
 */
export interface ToggleResponse {
  active: boolean;
  count: number;
}

/**
 * Community recreation result.
 */
export interface RecreateResponse {
  outfit: OutfitDto;
  unmatchedSlots: string[];
}

/**
 * Paged list envelope.
 */
export interface PagedResponse<T> {
  items: T[];
  page: number;
  pageSize: number;
  totalCount: number;
}

/**
 * Stripe checkout session returned for Premium signup.
 */
export interface CheckoutSessionDto {
  url: string;
  sessionId: string;
}

/**
 * API error body with a language-neutral code.
 */
export interface ApiErrorBody {
  code: string;
  message: string;
}
