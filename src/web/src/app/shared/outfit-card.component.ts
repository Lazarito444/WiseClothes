import { NgFor, NgIf } from '@angular/common';
import { Component, EventEmitter, Input, Output, inject } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ClosetItemDto, OutfitDto } from '../core/api/api.models';
import { AuthService } from '../core/auth.service';
import { I18nService } from '../core/i18n.service';
import { ItemImageComponent } from './item-image.component';

/**
 * Plan/publish intent emitted by the outfit card.
 */
export interface OutfitCardAction {
  outfitId: string;
  date: string;
  caption: string;
}

/**
 * Presentational outfit card: item cutouts, occasion/season/weather
 * snapshot, and optional swap / plan / publish actions. Parents own the
 * API calls and refresh their lists on the emitted events.
 */
@Component({
  selector: 'app-outfit-card',
  imports: [FormsModule, NgFor, NgIf, ItemImageComponent],
  styles: [
    `
      .items {
        display: grid;
        grid-template-columns: repeat(auto-fill, minmax(92px, 1fr));
        gap: 0.5rem;
      }
      .swaprow {
        display: flex;
        gap: 0.35rem;
        margin-top: 0.35rem;
      }
      .swaprow select {
        flex: 1;
        min-width: 0;
      }
      .meta {
        display: flex;
        flex-wrap: wrap;
        gap: 0.35rem;
        margin: 0.45rem 0;
      }
      .actions {
        display: flex;
        flex-wrap: wrap;
        gap: 0.45rem;
        align-items: end;
        margin-top: 0.6rem;
      }
      .actions label {
        display: flex;
        flex-direction: column;
        font-size: 0.78rem;
        font-weight: 600;
        gap: 0.2rem;
      }
    `,
  ],
  template: `
    <div class="items">
      <div *ngFor="let entry of outfit.items">
        <app-item-image
          [url]="entry.thumbnailUrl ?? entry.cutoutUrl"
          [placeholder]="i18n.codeLabel(entry.slot)"
          [alt]="i18n.codeLabel(entry.category)"
        ></app-item-image>
        <div class="caption">{{ i18n.codeLabel(entry.category) }} · {{ i18n.codeLabel(entry.color) }}</div>
        <div *ngIf="enableSwap" class="swaprow">
          <select [(ngModel)]="swapChoice[entry.outfitItemId]" name="swap-{{ entry.outfitItemId }}">
            <option value="">{{ i18n.t('swap') }}…</option>
            <option *ngFor="let candidate of candidatesFor(entry.category)" [value]="candidate.id">
              {{ i18n.codeLabel(candidate.color) }} {{ candidate.brand ?? '' }}
            </option>
          </select>
          <button type="button" (click)="doSwap(entry.outfitItemId)">{{ i18n.t('swap') }}</button>
        </div>
      </div>
    </div>
    <div class="meta">
      <span class="chip">{{ i18n.codeLabel(outfit.occasion) }}</span>
      <span class="chip">{{ i18n.codeLabel(outfit.season) }}</span>
      <span class="chip">{{ i18n.codeLabel(outfit.source) }}</span>
      <span class="chip" *ngIf="outfit.weatherTempMaxC !== null && outfit.weatherTempMaxC !== undefined">
        {{ displayTemp(outfit.weatherTempMaxC) }} {{ i18n.codeLabel(outfit.weatherCondition ?? '') }}
      </span>
    </div>
    <div *ngIf="enablePlan || enablePublish" class="actions">
      <label *ngIf="enablePlan">
        {{ i18n.t('addToCalendar') }}
        <input type="date" [(ngModel)]="planDate" name="plan-date-{{ outfit.id }}" />
      </label>
      <button *ngIf="enablePlan" type="button" (click)="doPlan()">{{ i18n.t('planned') }}</button>
      <label *ngIf="enablePublish" style="flex:1">
        {{ i18n.t('caption') }}
        <input [(ngModel)]="caption" name="caption-{{ outfit.id }}" />
      </label>
      <button *ngIf="enablePublish" type="button" (click)="doPublish()">{{ i18n.t('publish') }}</button>
    </div>
    <ng-content></ng-content>
  `,
})
export class OutfitCardComponent {
  /** Localization service. */
  public readonly i18n = inject(I18nService);

  /** Auth service (temperature-unit preference). */
  private readonly auth = inject(AuthService);

  /** Outfit to render. */
  @Input() public outfit!: OutfitDto;

  /** Caller's confirmed closet items (swap candidates). */
  @Input() public closetItems: ClosetItemDto[] = [];

  /** Show per-item swap controls. */
  @Input() public enableSwap = false;

  /** Show the plan-on-date action. */
  @Input() public enablePlan = false;

  /** Show the publish action. */
  @Input() public enablePublish = false;

  /** Emitted when an item swap is requested. */
  @Output() public readonly swapRequested = new EventEmitter<{
    outfitItemId: string;
    newClosetItemId: string;
  }>();

  /** Emitted when planning this outfit on a date. */
  @Output() public readonly planRequested = new EventEmitter<OutfitCardAction>();

  /** Emitted when publishing this outfit. */
  @Output() public readonly publishRequested = new EventEmitter<OutfitCardAction>();

  /** Swap selection per outfit-item id. */
  public swapChoice: Record<string, string> = {};

  /** Plan date (yyyy-MM-dd). */
  public planDate = new Date().toISOString().slice(0, 10);

  /** Publish caption. */
  public caption = '';

  /**
   * Closet items that can replace a slot's current item.
   * @param category garment category of the slot
   * @returns matching items
   */
  public candidatesFor(category: string): ClosetItemDto[] {
    return this.closetItems.filter((item) => item.category === category && !item.hasUnconfirmedTags);
  }

  /**
   * Emits the selected swap.
   * @param outfitItemId membership id being replaced
   */
  public doSwap(outfitItemId: string): void {
    const replacement = this.swapChoice[outfitItemId];
    if (replacement) {
      this.swapRequested.emit({ outfitItemId, newClosetItemId: replacement });
    }
  }

  /**
   * Emits a plan action for the chosen date.
   */
  public doPlan(): void {
    this.planRequested.emit({ outfitId: this.outfit.id, date: this.planDate, caption: '' });
  }

  /**
   * Emits a publish action with the caption.
   */
  public doPublish(): void {
    this.publishRequested.emit({ outfitId: this.outfit.id, date: this.planDate, caption: this.caption });
  }

  /**
   * Formats a Celsius temperature in the user's preferred unit.
   * @param celsius temperature in Celsius
   * @returns display string such as "72°F"
   */
  public displayTemp(celsius: number): string {
    const unit = this.auth.profile()?.temperatureUnit ?? 'Fahrenheit';
    if (unit === 'Celsius') {
      return `${Math.round(celsius)}°C`;
    }

    return `${Math.round((celsius * 9) / 5 + 32)}°F`;
  }
}
