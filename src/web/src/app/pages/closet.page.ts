import { NgFor, NgIf } from '@angular/common';
import { Component, OnDestroy, OnInit, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ApiService } from '../core/api.service';
import { ClosetItemDto, ItemTagsRequest, MeterSummary } from '../core/api/api.models';
import { AuthService } from '../core/auth.service';
import { I18nService } from '../core/i18n.service';
import { ItemImageComponent } from '../shared/item-image.component';
import { TagsFormComponent } from '../shared/tags-form.component';

/**
 * Digital closet: scan uploads with async AI tagging + polling, the
 * confirm/correct step for suggested tags, manual entry, filters, meters,
 * and deletion.
 */
@Component({
  selector: 'app-closet-page',
  imports: [FormsModule, NgFor, NgIf, ItemImageComponent, TagsFormComponent],
  styles: [
    `
      .grid {
        display: grid;
        grid-template-columns: repeat(auto-fill, minmax(210px, 1fr));
        gap: 1rem;
      }
      .meters {
        display: flex;
        flex-wrap: wrap;
        gap: 0.5rem;
        margin: 0.8rem 0;
      }
      .toolbar {
        display: flex;
        flex-wrap: wrap;
        gap: 0.6rem;
        align-items: end;
        margin: 0.8rem 0;
      }
      .toolbar label {
        display: flex;
        flex-direction: column;
        font-size: 0.8rem;
        font-weight: 600;
        gap: 0.2rem;
      }
    `,
  ],
  template: `
    <h1>{{ i18n.t('myCloset') }}</h1>
    <section class="card">
      <h2>{{ i18n.t('uploadPhoto') }}</h2>
      <p class="hint">{{ i18n.t('uploadHint') }}</p>
      <input type="file" accept="image/*" capture="environment" (change)="onFileSelected($event)" />
      <p *ngIf="scanMessage()" class="hint">{{ scanMessage() }}</p>
      <p *ngIf="needsRetake()" class="error">{{ i18n.t('needsRetake') }}</p>
      <p *ngIf="error()" class="error">{{ error() }}</p>
      <div>
        <button type="button" class="ghost" (click)="showManual.set(!showManual())">
          {{ i18n.t('addManually') }}
        </button>
      </div>
      <app-tags-form
        *ngIf="showManual()"
        [submitLabel]="i18n.t('addManually')"
        [defaultSizeSystem]="auth.profile()?.defaultSizeSystem ?? 'US'"
        (saved)="createManual($event)"
        (cancelled)="showManual.set(false)"
        [allowCancel]="true"
      ></app-tags-form>
    </section>

    <div class="meters" *ngIf="meters() as summary">
      <span class="chip">{{ i18n.t('metersScans') }}: {{ summary.scansUsedThisMonth }}/{{ summary.scansLimitPerMonth }}</span>
      <span class="chip">{{ i18n.t('metersCloset') }}: {{ summary.closetItemCount }}/{{ summary.closetLimit }}</span>
      <span class="chip" *ngIf="!summary.isPremium">
        {{ i18n.t('metersGenerations') }}: {{ summary.generationsUsedThisWeek }}/{{ summary.generationsLimitThisWeek }}
      </span>
      <span class="chip" *ngIf="summary.isPremium">{{ i18n.t('metersPremium') }}</span>
    </div>

    <div class="toolbar">
      <label>
        {{ i18n.codeLabel('Top') }}
        <select [(ngModel)]="filterCategory" (ngModelChange)="reload()">
          <option value=""></option>
          <option *ngFor="let option of categories" [value]="option">{{ i18n.codeLabel(option) }}</option>
        </select>
      </label>
      <label>
        <input type="checkbox" [(ngModel)]="unconfirmedOnly" (ngModelChange)="reload()" />
        {{ i18n.t('tapToConfirm') }}
      </label>
      <button type="button" (click)="reload()">{{ i18n.t('refresh') }}</button>
    </div>

    <p *ngIf="items().length === 0" class="hint">{{ i18n.t('noItems') }}</p>
    <div class="grid">
      <article class="card" *ngFor="let item of items()">
        <app-item-image
          [url]="imageUrl(item, 'thumbnail') ?? imageUrl(item, 'original')"
          [placeholder]="i18n.codeLabel(item.category)"
          [alt]="i18n.codeLabel(item.category)"
        ></app-item-image>
        <h3>
          {{ i18n.codeLabel(item.category) }} · {{ i18n.codeLabel(item.color) }}
          <span class="chip" *ngIf="item.hasUnconfirmedTags">{{ i18n.t('tapToConfirm') }}</span>
        </h3>
        <p class="hint">
          {{ i18n.codeLabel(item.pattern) }} · {{ i18n.codeLabel(item.season) }} ·
          <span *ngFor="let occasion of item.occasions; let last = last">{{ i18n.codeLabel(occasion) }}{{ last ? '' : ', ' }}</span>
          <span *ngIf="item.sizeLabel"> · {{ item.sizeLabel }} {{ i18n.codeLabel(item.sizeSystem) }}</span>
        </p>
        <div *ngIf="item.hasUnconfirmedTags && confirmingId() !== item.id">
          <button type="button" class="primary" (click)="confirmingId.set(item.id)">{{ i18n.t('confirmTags') }}</button>
        </div>
        <app-tags-form
          *ngIf="confirmingId() === item.id"
          [item]="item"
          [submitLabel]="i18n.t('confirmTags')"
          (saved)="confirmTags(item.id, $event)"
          (cancelled)="confirmingId.set(null)"
          [allowCancel]="true"
        ></app-tags-form>
        <button type="button" class="ghost" (click)="remove(item.id)">{{ i18n.t('deleteItem') }}</button>
      </article>
    </div>
  `,
})
export class ClosetPage implements OnInit, OnDestroy {
  /** Localization service. */
  public readonly i18n = inject(I18nService);

  /** Auth service (profile/default size system). */
  public readonly auth = inject(AuthService);

  /** Closet items. */
  public readonly items = signal<ClosetItemDto[]>([]);

  /** Meter snapshot. */
  public readonly meters = signal<MeterSummary | null>(null);

  /** Whether the manual-entry form is shown. */
  public readonly showManual = signal(false);

  /** Item id currently being confirmed/edited. */
  public readonly confirmingId = signal<string | null>(null);

  /** Scan progress message. */
  public readonly scanMessage = signal<string | null>(null);

  /** Whether the last scan needs a retake. */
  public readonly needsRetake = signal(false);

  /** Localized error text. */
  public readonly error = signal<string | null>(null);

  /** Category filter value. */
  public filterCategory = '';

  /** Unconfirmed-only filter. */
  public unconfirmedOnly = false;

  /** Category filter options. */
  public readonly categories = ['Top', 'Bottom', 'Layer', 'Outerwear', 'Footwear', 'Dress', 'Accessory'];

  /** API service. */
  private readonly api = inject(ApiService);

  /** Poll timer. */
  private pollTimer: ReturnType<typeof setTimeout> | null = null;

  /**
   * Loads the closet and meters on init.
   */
  public ngOnInit(): void {
    this.reload();
    this.auth.loadProfile().subscribe({ error: () => undefined });
  }

  /**
   * Stops scan polling.
   */
  public ngOnDestroy(): void {
    if (this.pollTimer) {
      clearTimeout(this.pollTimer);
    }
  }

  /**
   * Reloads items (with current filters) and meters.
   */
  public reload(): void {
    this.error.set(null);
    this.api
      .listItems(this.filterCategory || undefined, undefined, this.unconfirmedOnly)
      .subscribe({
        next: (page) => this.items.set(page.items),
        error: (err: unknown) => this.error.set(this.api.errorMessage(err, this.i18n.labels())),
      });
    this.api.getMeters().subscribe({
      next: (meters) => this.meters.set(meters),
      error: () => undefined,
    });
  }

  /**
   * Returns the URL for an image role, if present.
   * @param item closet item
   * @param role image role (thumbnail/original/cutout)
   * @returns API-relative URL or null
   */
  public imageUrl(item: ClosetItemDto, role: string): string | null {
    return item.images.find((image) => image.role === role)?.url ?? null;
  }

  /**
   * Handles a selected photo: uploads, then polls the scan job.
   * @param event file input change event
   */
  public onFileSelected(event: Event): void {
    const input = event.target as HTMLInputElement;
    const file = input.files?.[0];
    input.value = '';
    if (!file) {
      return;
    }

    this.needsRetake.set(false);
    this.error.set(null);
    this.scanMessage.set(this.i18n.t('awaitingTags'));
    this.api.createScan(file).subscribe({
      next: (created) => this.pollScan(created.scanJobId, 0),
      error: (err: unknown) => {
        this.scanMessage.set(null);
        this.error.set(this.api.errorMessage(err, this.i18n.labels()));
      },
    });
  }

  /**
   * Creates a manual item and reloads.
   * @param tags confirmed tags
   */
  public createManual(tags: ItemTagsRequest): void {
    this.api.createItem(tags).subscribe({
      next: () => {
        this.showManual.set(false);
        this.reload();
      },
      error: (err: unknown) => this.error.set(this.api.errorMessage(err, this.i18n.labels())),
    });
  }

  /**
   * Confirms AI-suggested tags after a scan.
   * @param itemId item id
   * @param tags confirmed/corrected tags
   */
  public confirmTags(itemId: string, tags: ItemTagsRequest): void {
    this.api.updateItemTags(itemId, tags).subscribe({
      next: () => {
        this.confirmingId.set(null);
        this.reload();
      },
      error: (err: unknown) => this.error.set(this.api.errorMessage(err, this.i18n.labels())),
    });
  }

  /**
   * Deletes an item and reloads.
   * @param itemId item id
   */
  public remove(itemId: string): void {
    this.api.deleteItem(itemId).subscribe({
      next: () => this.reload(),
      error: (err: unknown) => this.error.set(this.api.errorMessage(err, this.i18n.labels())),
    });
  }

  /**
   * Polls a scan job until it tags, needs a retake, or times out.
   * @param scanJobId job id
   * @param attempt poll attempt count
   */
  private pollScan(scanJobId: string, attempt: number): void {
    this.api.getScan(scanJobId).subscribe({
      next: (status) => {
        if (status.status === 'Tagged') {
          this.scanMessage.set(null);
          this.reload();
          return;
        }

        if (status.status === 'NeedsRetake') {
          this.scanMessage.set(null);
          this.needsRetake.set(true);
          this.reload();
          return;
        }

        if (status.status === 'Failed' || attempt >= 40) {
          this.scanMessage.set(null);
          this.error.set(status.errorCode ? this.i18n.codeLabel(status.errorCode) : this.i18n.t('errorsTitle'));
          return;
        }

        this.pollTimer = setTimeout(() => this.pollScan(scanJobId, attempt + 1), 1500);
      },
      error: (err: unknown) => {
        this.scanMessage.set(null);
        this.error.set(this.api.errorMessage(err, this.i18n.labels()));
      },
    });
  }
}
