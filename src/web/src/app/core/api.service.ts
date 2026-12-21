import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable, map } from 'rxjs';
import {
  CalendarEntryDto,
  CheckoutSessionDto,
  ClosetItemDto,
  CommunityPostDto,
  GenerateOutfitsResponse,
  ItemTagsRequest,
  MeterSummary,
  OutfitDto,
  PagedResponse,
  RecreateResponse,
  ScanCreatedResponse,
  ScanStatusResponse,
  ToggleResponse,
  UserProfile,
  WeatherCityDto,
  WeatherForecastDto,
} from './api/api.models';
import { environment } from '../../environments/environment';

/**
 * Typed client for the WiseClothes API (contract snapshot in contracts/).
 * Every method maps 1:1 to a v1 endpoint.
 */
@Injectable({ providedIn: 'root' })
export class ApiService {
  /** HTTP client. */
  private readonly http = inject(HttpClient);

  /** Cache of authenticated image blob URLs, keyed by API-relative URL. */
  private readonly imageCache = new Map<string, Promise<string>>();

  /**
   * Loads one closet item image as an object URL (img tags cannot send the
   * Authorization header, so images are fetched as blobs).
   * @param relativeUrl API-relative image URL from a DTO
   * @returns promise resolving to a blob object URL
   */
  public imageObjectUrl(relativeUrl: string): Promise<string> {
    const cached = this.imageCache.get(relativeUrl);
    if (cached) {
      return cached;
    }

    const pending = fetch(`${environment.apiBaseUrl}${relativeUrl}`, {
      headers: { Authorization: `Bearer ${localStorage.getItem('wc.accessToken') ?? ''}` },
    })
      .then(async (response) => {
        if (!response.ok) {
          throw new Error(`Image request failed: ${response.status}`);
        }

        const blob = await response.blob();
        return URL.createObjectURL(blob);
      })
      .catch((error: unknown) => {
        this.imageCache.delete(relativeUrl);
        throw error;
      });
    this.imageCache.set(relativeUrl, pending);
    return pending;
  }

  /**
   * Clears cached image URLs (call on sign-out).
   */
  public clearImageCache(): void {
    for (const [url, pending] of this.imageCache) {
      void pending
        .then((objectUrl) => URL.revokeObjectURL(objectUrl))
        .catch(() => undefined);
      this.imageCache.delete(url);
    }
  }

  /**
   * Lists closet items.
   * @param category optional category filter
   * @param occasion optional occasion filter
   * @param unconfirmedOnly only items awaiting tag confirmation
   * @returns paged items
   */
  public listItems(
    category?: string,
    occasion?: string,
    unconfirmedOnly = false,
  ): Observable<PagedResponse<ClosetItemDto>> {
    let params = new HttpParams().set('page', '1').set('pageSize', '200');
    if (category) {
      params = params.set('category', category);
    }

    if (occasion) {
      params = params.set('occasion', occasion);
    }

    if (unconfirmedOnly) {
      params = params.set('unconfirmedOnly', 'true');
    }

    return this.http.get<PagedResponse<ClosetItemDto>>(`${environment.apiBaseUrl}/api/v1/items`, { params });
  }

  /**
   * Creates a manually entered item.
   * @param body tags
   * @returns created item
   */
  public createItem(body: ItemTagsRequest): Observable<ClosetItemDto> {
    return this.http.post<ClosetItemDto>(`${environment.apiBaseUrl}/api/v1/items`, body);
  }

  /**
   * Confirms or corrects an item's tags.
   * @param itemId item id
   * @param body tags
   * @returns updated item
   */
  public updateItemTags(itemId: string, body: ItemTagsRequest): Observable<ClosetItemDto> {
    return this.http.put<ClosetItemDto>(`${environment.apiBaseUrl}/api/v1/items/${itemId}/tags`, body);
  }

  /**
   * Deletes an item.
   * @param itemId item id
   * @returns completion
   */
  public deleteItem(itemId: string): Observable<unknown> {
    return this.http.delete(`${environment.apiBaseUrl}/api/v1/items/${itemId}`);
  }

  /**
   * Uploads a garment photo for async AI tagging.
   * @param file image file
   * @returns accepted scan ids
   */
  public createScan(file: File): Observable<ScanCreatedResponse> {
    const form = new FormData();
    form.append('file', file);
    return this.http.post<ScanCreatedResponse>(`${environment.apiBaseUrl}/api/v1/scans`, form);
  }

  /**
   * Polls a scan job.
   * @param scanJobId job id
   * @returns job status
   */
  public getScan(scanJobId: string): Observable<ScanStatusResponse> {
    return this.http.get<ScanStatusResponse>(`${environment.apiBaseUrl}/api/v1/scans/${scanJobId}`);
  }

  /**
   * Lists outfits.
   * @returns paged outfits
   */
  public listOutfits(): Observable<PagedResponse<OutfitDto>> {
    return this.http.get<PagedResponse<OutfitDto>>(`${environment.apiBaseUrl}/api/v1/outfits`, {
      params: new HttpParams().set('pageSize', '100'),
    });
  }

  /**
   * Creates a manual outfit.
   * @param body selections and metadata
   * @returns created outfit
   */
  public createOutfit(body: Record<string, unknown>): Observable<OutfitDto> {
    return this.http.post<OutfitDto>(`${environment.apiBaseUrl}/api/v1/outfits`, body);
  }

  /**
   * Generates outfits (metered per outfit shown).
   * @param body occasion/date/city/count
   * @returns generated outfits with meters
   */
  public generateOutfits(body: Record<string, unknown>): Observable<GenerateOutfitsResponse> {
    return this.http.post<GenerateOutfitsResponse>(`${environment.apiBaseUrl}/api/v1/outfits/generate`, body);
  }

  /**
   * Swaps an outfit item for another item in the same slot (free).
   * @param outfitId outfit id
   * @param outfitItemId membership id
   * @param newClosetItemId replacement item id
   * @returns updated outfit
   */
  public swapOutfitItem(outfitId: string, outfitItemId: string, newClosetItemId: string): Observable<OutfitDto> {
    return this.http.post<OutfitDto>(`${environment.apiBaseUrl}/api/v1/outfits/${outfitId}/swap`, {
      outfitItemId,
      newClosetItemId,
    });
  }

  /**
   * Deletes an outfit.
   * @param outfitId outfit id
   * @returns completion
   */
  public deleteOutfit(outfitId: string): Observable<unknown> {
    return this.http.delete(`${environment.apiBaseUrl}/api/v1/outfits/${outfitId}`);
  }

  /**
   * Lists calendar entries in a range.
   * @param from range start (yyyy-MM-dd)
   * @param to range end (yyyy-MM-dd)
   * @returns entries
   */
  public listCalendar(from: string, to: string): Observable<CalendarEntryDto[]> {
    return this.http.get<CalendarEntryDto[]>(`${environment.apiBaseUrl}/api/v1/calendar`, {
      params: new HttpParams().set('from', from).set('to', to),
    });
  }

  /**
   * Creates a calendar entry (weather snapshotted server-side).
   * @param body outfit/date/kind/city
   * @returns created entry
   */
  public createCalendarEntry(body: Record<string, unknown>): Observable<CalendarEntryDto> {
    return this.http.post<CalendarEntryDto>(`${environment.apiBaseUrl}/api/v1/calendar`, body);
  }

  /**
   * Updates a calendar entry (e.g. mark planned as worn).
   * @param entryId entry id
   * @param body partial entry fields
   * @returns updated entry
   */
  public updateCalendarEntry(entryId: string, body: Record<string, unknown>): Observable<CalendarEntryDto> {
    return this.http.patch<CalendarEntryDto>(`${environment.apiBaseUrl}/api/v1/calendar/${entryId}`, body);
  }

  /**
   * Deletes a calendar entry.
   * @param entryId entry id
   * @returns completion
   */
  public deleteCalendarEntry(entryId: string): Observable<unknown> {
    return this.http.delete(`${environment.apiBaseUrl}/api/v1/calendar/${entryId}`);
  }

  /**
   * Lists selectable weather cities.
   * @returns cities
   */
  public listCities(): Observable<WeatherCityDto[]> {
    return this.http.get<WeatherCityDto[]>(`${environment.apiBaseUrl}/api/v1/weather/cities`);
  }

  /**
   * Gets a forecast for a city and date.
   * @param cityId city code
   * @param date yyyy-MM-dd
   * @returns forecast
   */
  public getForecast(cityId: string, date: string): Observable<WeatherForecastDto> {
    return this.http.get<WeatherForecastDto>(`${environment.apiBaseUrl}/api/v1/weather/forecast`, {
      params: new HttpParams().set('cityId', cityId).set('date', date),
    });
  }

  /**
   * Lists the community feed.
   * @returns paged posts
   */
  public communityFeed(): Observable<PagedResponse<CommunityPostDto>> {
    return this.http.get<PagedResponse<CommunityPostDto>>(`${environment.apiBaseUrl}/api/v1/community/feed`, {
      params: new HttpParams().set('pageSize', '50'),
    });
  }

  /**
   * Lists saved community posts.
   * @returns saved posts
   */
  public communitySaved(): Observable<CommunityPostDto[]> {
    return this.http.get<CommunityPostDto[]>(`${environment.apiBaseUrl}/api/v1/community/saved`);
  }

  /**
   * Publishes an outfit.
   * @param outfitId outfit id
   * @param caption caption
   * @returns created post
   */
  public publishPost(outfitId: string, caption: string): Observable<CommunityPostDto> {
    return this.http.post<CommunityPostDto>(`${environment.apiBaseUrl}/api/v1/community/posts`, {
      outfitId,
      caption: caption || null,
    });
  }

  /**
   * Toggles a like.
   * @param postId post id
   * @returns new state and count
   */
  public toggleLike(postId: string): Observable<ToggleResponse> {
    return this.http.post<ToggleResponse>(`${environment.apiBaseUrl}/api/v1/community/posts/${postId}/like`, {});
  }

  /**
   * Toggles a save.
   * @param postId post id
   * @returns new state and count
   */
  public toggleSave(postId: string): Observable<ToggleResponse> {
    return this.http.post<ToggleResponse>(`${environment.apiBaseUrl}/api/v1/community/posts/${postId}/save`, {});
  }

  /**
   * Recreates a community outfit from the caller's closet.
   * @param postId post id
   * @returns recreated outfit and unmatched slots
   */
  public recreatePost(postId: string): Observable<RecreateResponse> {
    return this.http.post<RecreateResponse>(`${environment.apiBaseUrl}/api/v1/community/posts/${postId}/recreate`, {});
  }

  /**
   * Updates the profile.
   * @param body partial profile fields
   * @returns updated profile
   */
  public updateProfile(body: Record<string, unknown>): Observable<UserProfile> {
    return this.http.patch<UserProfile>(`${environment.apiBaseUrl}/api/v1/me`, body);
  }

  /**
   * Requests a password-reset email (the API always answers generically).
   * @param email account email
   * @returns completion
   */
  public forgotPassword(email: string): Observable<unknown> {
    return this.http.post(`${environment.apiBaseUrl}/api/v1/auth/password/forgot`, { email });
  }

  /**
   * Sets a new password with the emailed token, revoking all sessions.
   * @param token emailed token
   * @param newPassword new password
   * @returns completion
   */
  public resetPassword(token: string, newPassword: string): Observable<unknown> {
    return this.http.post(`${environment.apiBaseUrl}/api/v1/auth/password/reset`, { token, newPassword });
  }

  /**
   * Verifies the email with the emailed token (single use).
   * @param token emailed token
   * @returns completion
   */
  public verifyEmail(token: string): Observable<unknown> {
    return this.http.post(`${environment.apiBaseUrl}/api/v1/auth/email/verify`, { token });
  }

  /**
   * Downloads all data stored about the caller as a JSON file.
   * @returns the export document as a blob response
   */
  public exportAccount(): Observable<Blob> {
    return this.http.get(`${environment.apiBaseUrl}/api/v1/me/export`, { responseType: 'blob' });
  }

  /**
   * Deletes the caller's account after password re-authentication.
   * @param password current password
   * @returns completion
   */
  public deleteAccount(password: string): Observable<unknown> {
    return this.http.delete(`${environment.apiBaseUrl}/api/v1/me`, { body: { password } });
  }

  /**
   * Gets the meter snapshot.
   * @returns meters
   */
  public getMeters(): Observable<MeterSummary> {
    return this.http.get<MeterSummary>(`${environment.apiBaseUrl}/api/v1/me/meters`);
  }

  /**
   * Creates a Stripe Checkout session for Premium (subscription).
   * The server falls back to configured success/cancel URLs when empty.
   * @returns hosted checkout URL to redirect to
   */
  public createPremiumCheckout(): Observable<CheckoutSessionDto> {
    return this.http.post<CheckoutSessionDto>(`${environment.apiBaseUrl}/api/v1/me/entitlement/checkout`, {});
  }

  /**
   * Development-only Premium activation.
   * @returns updated profile
   */
  public activatePremiumDev(): Observable<UserProfile> {
    return this.http.post<UserProfile>(`${environment.apiBaseUrl}/api/v1/me/entitlement/activate`, {});
  }

  /**
   * Creates an invite code.
   * @returns plaintext code and expiry
   */
  public createInviteCode(): Observable<{ code: string; expiresAtUtc: string }> {
    return this.http.post<{ code: string; expiresAtUtc: string }>(
      `${environment.apiBaseUrl}/api/v1/me/invite-codes`,
      { maxUses: 1 },
    );
  }

  /**
   * Extracts a language-neutral error code from an HTTP failure.
   * @param error unknown error value
   * @returns error code (falls back to validation_failed)
   */
  public errorCode(error: unknown): string {
    const maybe = error as { error?: { code?: string } };
    return maybe?.error?.code ?? 'validation_failed';
  }

  /**
   * Maps an error to a user-visible message through the current locale dictionary.
   * @param error unknown error value
   * @param labels active code-label dictionary
   * @returns localized message
   */
  public errorMessage(error: unknown, labels: Record<string, string>): string {
    const code = this.errorCode(error);
    return labels[code] ?? code;
  }

  /**
   * Creates a one-shot observable from a promise image load.
   * @param relativeUrl API-relative image URL
   * @returns object URL
   */
  public imageUrl$(relativeUrl: string): Observable<string> {
    return new Observable<string>((subscriber) => {
      this.imageObjectUrl(relativeUrl)
        .then((url) => {
          subscriber.next(url);
          subscriber.complete();
        })
        .catch((error: unknown) => subscriber.error(error));
    }).pipe(map((url) => url));
  }
}
