import { NgFor, NgIf } from '@angular/common';
import { Component, EventEmitter, Input, OnChanges, Output, inject } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ClosetItemDto, ItemTagsRequest } from '../core/api/api.models';
import { I18nService } from '../core/i18n.service';

/**
 * Categories offered in the tag editor.
 */
const CATEGORIES = ['Top', 'Bottom', 'Layer', 'Outerwear', 'Footwear', 'Dress', 'Accessory'];

/**
 * Colors offered in the tag editor.
 */
const COLORS = [
  'Unknown', 'Black', 'White', 'Gray', 'Brown', 'Beige', 'Red', 'Orange', 'Yellow', 'Green', 'Blue', 'Navy', 'Purple', 'Pink', 'Multicolor',
];

/**
 * Patterns offered in the tag editor.
 */
const PATTERNS = ['Unknown', 'Solid', 'Striped', 'Checkered', 'Floral', 'Graphic', 'PolkaDot', 'Animal', 'Abstract'];

/**
 * Seasons offered in the tag editor.
 */
const SEASONS = ['Spring', 'Summer', 'Autumn', 'Winter', 'AllSeason'];

/**
 * Occasions offered in the tag editor.
 */
const OCCASIONS = ['Casual', 'Work', 'Formal', 'Sport', 'Evening', 'Beach', 'Home', 'Travel'];

/**
 * Fits offered in the tag editor.
 */
const FITS = ['Unknown', 'Regular', 'Slim', 'Relaxed', 'Oversized', 'Tailored'];

/**
 * Size systems offered in the tag editor.
 */
const SIZE_SYSTEMS = ['US', 'MX', 'BR', 'EU', 'UK', 'International'];

/**
 * Fast confirm/correct editor for garment tags. Used after a scan (AI
 * suggestions prefilled) and for manual entries. Emits a validated tag set.
 */
@Component({
  selector: 'app-tags-form',
  imports: [FormsModule, NgFor, NgIf],
  styles: [
    `
      .grid {
        display: grid;
        grid-template-columns: repeat(auto-fit, minmax(150px, 1fr));
        gap: 0.6rem;
      }
      label {
        display: flex;
        flex-direction: column;
        gap: 0.25rem;
        font-size: 0.82rem;
        font-weight: 600;
      }
      .checks {
        display: flex;
        flex-wrap: wrap;
        gap: 0.4rem 0.8rem;
        padding-top: 0.3rem;
      }
      .checks label {
        flex-direction: row;
        align-items: center;
        font-weight: 500;
      }
    `,
  ],
  template: `
    <form (ngSubmit)="submit()">
      <div class="grid">
        <label>
          {{ i18n.codeLabel('Top') }} / {{ i18n.codeLabel('Bottom') }}…
          <select name="category" [(ngModel)]="category">
            <option *ngFor="let option of categories" [value]="option">{{ i18n.codeLabel(option) }}</option>
          </select>
        </label>
        <label>
          {{ i18n.codeLabel('White') }}
          <select name="color" [(ngModel)]="color">
            <option *ngFor="let option of colors" [value]="option">{{ i18n.codeLabel(option) }}</option>
          </select>
        </label>
        <label>
          {{ i18n.codeLabel('Solid') }}
          <select name="pattern" [(ngModel)]="pattern">
            <option *ngFor="let option of patterns" [value]="option">{{ i18n.codeLabel(option) }}</option>
          </select>
        </label>
        <label>
          {{ i18n.codeLabel('AllSeason') }}
          <select name="season" [(ngModel)]="season">
            <option *ngFor="let option of seasons" [value]="option">{{ i18n.codeLabel(option) }}</option>
          </select>
        </label>
        <label>
          {{ i18n.codeLabel('Regular') }}
          <select name="fit" [(ngModel)]="fit">
            <option *ngFor="let option of fits" [value]="option">{{ i18n.codeLabel(option) }}</option>
          </select>
        </label>
        <label>
          {{ i18n.codeLabel('International') }}
          <input name="sizeLabel" [(ngModel)]="sizeLabel" placeholder="M / 32" />
        </label>
        <label>
          {{ i18n.t('sizeSystem') }}
          <select name="sizeSystem" [(ngModel)]="sizeSystem">
            <option *ngFor="let option of sizeSystems" [value]="option">{{ i18n.codeLabel(option) }}</option>
          </select>
        </label>
        <label>
          Brand
          <input name="brand" [(ngModel)]="brand" />
        </label>
      </div>
      <div class="checks" role="group" aria-label="Occasions">
        <label *ngFor="let option of occasionsList">
          <input type="checkbox" name="occ-{{ option }}" [(ngModel)]="occasionChecks[option]" />
          {{ i18n.codeLabel(option) }}
        </label>
      </div>
      <label style="margin-top:0.6rem">
        Notes
        <input name="notes" [(ngModel)]="notes" />
      </label>
      <p *ngIf="error" class="error">{{ i18n.codeLabel(error) }}</p>
      <button type="submit" class="primary" style="margin-top:0.7rem">{{ submitLabel }}</button>
      <button *ngIf="allowCancel" type="button" class="ghost" (click)="cancelled.emit()">{{ i18n.t('cancel') }}</button>
    </form>
  `,
})
export class TagsFormComponent implements OnChanges {
  /** Localization service. */
  public readonly i18n = inject(I18nService);

  /** Item whose tags prefill the form (scan suggestions or existing item). */
  @Input() public item: ClosetItemDto | null = null;

  /** Default size system for manual entries. */
  @Input() public defaultSizeSystem = 'US';

  /** Submit button label. */
  @Input() public submitLabel = 'Save';

  /** Whether a cancel button is shown. */
  @Input() public allowCancel = false;

  /** Emitted with the confirmed tag set on submit. */
  @Output() public readonly saved = new EventEmitter<ItemTagsRequest>();

  /** Emitted when the user cancels. */
  @Output() public readonly cancelled = new EventEmitter<void>();

  /** Category options. */
  public readonly categories = CATEGORIES;

  /** Color options. */
  public readonly colors = COLORS;

  /** Pattern options. */
  public readonly patterns = PATTERNS;

  /** Season options. */
  public readonly seasons = SEASONS;

  /** Occasion options. */
  public readonly occasionsList = OCCASIONS;

  /** Fit options. */
  public readonly fits = FITS;

  /** Size-system options. */
  public readonly sizeSystems = SIZE_SYSTEMS;

  /** Selected category. */
  public category = 'Top';

  /** Selected color. */
  public color = 'Unknown';

  /** Selected pattern. */
  public pattern = 'Unknown';

  /** Selected season. */
  public season = 'AllSeason';

  /** Selected fit. */
  public fit = 'Unknown';

  /** Size label text. */
  public sizeLabel = '';

  /** Selected size system. */
  public sizeSystem = 'US';

  /** Brand text. */
  public brand = '';

  /** Notes text. */
  public notes = '';

  /** Occasion checkbox state by code. */
  public occasionChecks: Record<string, boolean> = {};

  /** Last validation error code. */
  public error: string | null = null;

  /**
   * Prefills the form from the input item (or defaults for manual entry).
   */
  public ngOnChanges(): void {
    const item = this.item;
    this.category = item?.category ?? 'Top';
    this.color = item?.color ?? 'Unknown';
    this.pattern = item?.pattern ?? 'Unknown';
    this.season = item?.season ?? 'AllSeason';
    this.fit = item?.fit ?? 'Unknown';
    this.sizeLabel = item?.sizeLabel ?? '';
    this.sizeSystem = item?.sizeSystem ?? this.defaultSizeSystem;
    this.brand = item?.brand ?? '';
    this.notes = item?.notes ?? '';
    this.occasionChecks = {};
    const selected = item?.occasions ?? ['Casual'];
    for (const occasion of OCCASIONS) {
      this.occasionChecks[occasion] = selected.includes(occasion);
    }

    this.error = null;
  }

  /**
   * Validates occasions and emits the tag set.
   */
  public submit(): void {
    const occasions = OCCASIONS.filter((occasion) => this.occasionChecks[occasion]);
    if (occasions.length === 0) {
      this.error = 'validation_failed';
      return;
    }

    this.error = null;
    this.saved.emit({
      category: this.category,
      color: this.color,
      pattern: this.pattern,
      season: this.season,
      occasions,
      fit: this.fit,
      sizeLabel: this.sizeLabel.trim() || null,
      sizeSystem: this.sizeSystem,
      brand: this.brand.trim() || null,
      notes: this.notes.trim() || null,
    });
  }
}
