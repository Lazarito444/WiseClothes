import { NgFor, NgIf } from '@angular/common';
import { Component, OnInit, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ApiService } from '../core/api.service';
import { ClosetItemDto, OutfitDto, WeatherCityDto } from '../core/api/api.models';
import { AuthService } from '../core/auth.service';
import { I18nService } from '../core/i18n.service';
import { OutfitCardComponent } from '../shared/outfit-card.component';
import type { OutfitCardAction } from '../shared/outfit-card-action';

/**
 * Outfits page: metered generation (weather-aware), the free manual
 * builder, swap editing, plan-to-calendar, and publishing.
 */
@Component({
  selector: 'app-outfits-page',
  imports: [FormsModule, NgFor, NgIf, OutfitCardComponent],
  styles: [
    `
      .formgrid {
        display: flex;
        flex-wrap: wrap;
        gap: 0.6rem;
        align-items: end;
      }
      .formgrid label {
        display: flex;
        flex-direction: column;
        font-size: 0.8rem;
        font-weight: 600;
        gap: 0.2rem;
      }
      .builder {
        display: grid;
        grid-template-columns: repeat(auto-fill, minmax(190px, 1fr));
        gap: 0.4rem;
      }
      .stack {
        display: flex;
        flex-direction: column;
        gap: 1rem;
      }
    `,
  ],
  template: `
    <h1>{{ i18n.t('navOutfits') }}</h1>
    <p *ngIf="error()" class="error">{{ error() }}</p>
    <p *ngIf="message()" class="hint">{{ message() }}</p>

    <section class="card">
      <h2>{{ i18n.t('generate') }}</h2>
      <p class="hint">{{ i18n.t('generationHint') }}</p>
      <div class="formgrid">
        <label>
          {{ i18n.codeLabel('Casual') }}
          <select [(ngModel)]="occasion">
            <option *ngFor="let option of occasions" [value]="option">{{ i18n.codeLabel(option) }}</option>
          </select>
        </label>
        <label>
          {{ i18n.t('planned') }}
          <input type="date" [(ngModel)]="date" />
        </label>
        <label>
          {{ i18n.t('pickCity') }}
          <select [(ngModel)]="cityId">
            <option value="">{{ i18n.t('noCity') }}</option>
            <option *ngFor="let city of cities()" [value]="city.id">{{ city.name }}, {{ city.countryCode }}</option>
          </select>
        </label>
        <label>
          {{ i18n.t('metersGenerations') }} (1-5)
          <input type="number" min="1" max="5" [(ngModel)]="count" style="width:4.5rem" />
        </label>
        <button type="button" class="primary" (click)="generate()" [disabled]="busy()">{{ i18n.t('generate') }}</button>
      </div>
      <div class="stack" style="margin-top:1rem">
        <article class="card inner" *ngFor="let outfit of generated()">
          <h3>{{ i18n.codeLabel(outfit.source) }}</h3>
          <app-outfit-card
            [outfit]="outfit"
            [closetItems]="closetItems()"
            [enableSwap]="true"
            [enablePlan]="true"
            [enablePublish]="true"
            (swapRequested)="swap(outfit, $event.outfitItemId, $event.newClosetItemId)"
            (planRequested)="plan($event)"
            (publishRequested)="publish($event)"
          ></app-outfit-card>
        </article>
      </div>
    </section>

    <section class="card">
      <h2>{{ i18n.t('manualBuilder') }}</h2>
      <div class="builder">
        <label *ngFor="let item of closetItems()" class="hint">
          <input type="checkbox" [checked]="!!selected[item.id]" (change)="toggleSelection(item.id, $event)" />
          {{ i18n.codeLabel(item.category) }} · {{ i18n.codeLabel(item.color) }}
          <span *ngIf="item.hasUnconfirmedTags">({{ i18n.t('tapToConfirm') }})</span>
        </label>
      </div>
      <div class="formgrid" style="margin-top:0.7rem">
        <label>
          {{ i18n.codeLabel('Casual') }}
          <select [(ngModel)]="manualOccasion">
            <option *ngFor="let option of occasions" [value]="option">{{ i18n.codeLabel(option) }}</option>
          </select>
        </label>
        <button type="button" class="primary" (click)="createManual()">{{ i18n.t('createOutfit') }}</button>
      </div>
    </section>

    <h2>{{ i18n.t('myOutfits') }}</h2>
    <p *ngIf="outfits().length === 0" class="hint">{{ i18n.t('noOutfits') }}</p>
    <div class="stack">
      <article class="card" *ngFor="let outfit of outfits()">
        <h3>{{ outfit.title ?? i18n.codeLabel(outfit.source) }}</h3>
        <app-outfit-card
          [outfit]="outfit"
          [closetItems]="closetItems()"
          [enableSwap]="true"
          [enablePlan]="true"
          [enablePublish]="true"
          (swapRequested)="swap(outfit, $event.outfitItemId, $event.newClosetItemId)"
          (planRequested)="plan($event)"
          (publishRequested)="publish($event)"
        ></app-outfit-card>
        <button type="button" class="ghost" (click)="remove(outfit.id)">{{ i18n.t('deleteItem') }}</button>
      </article>
    </div>
  `,
})
export class OutfitsPage implements OnInit {
  /** Localization service. */
  public readonly i18n = inject(I18nService);

  /** Generated outfits awaiting action. */
  public readonly generated = signal<OutfitDto[]>([]);

  /** Saved outfits. */
  public readonly outfits = signal<OutfitDto[]>([]);

  /** Confirmed closet items (builder + swap candidates). */
  public readonly closetItems = signal<ClosetItemDto[]>([]);

  /** Weather cities. */
  public readonly cities = signal<WeatherCityDto[]>([]);

  /** Busy flag for generation. */
  public readonly busy = signal(false);

  /** Localized error text. */
  public readonly error = signal<string | null>(null);

  /** Success message. */
  public readonly message = signal<string | null>(null);

  /** Generation occasion. */
  public occasion = 'Casual';

  /** Generation date. */
  public date = new Date().toISOString().slice(0, 10);

  /** Generation city id (empty = profile preference). */
  public cityId = '';

  /** Number of outfits to generate. */
  public count = 3;

  /** Manual builder occasion. */
  public manualOccasion = 'Casual';

  /** Builder selections by item id (slot = item category). */
  public selected: Record<string, boolean> = {};

  /** Occasion options. */
  public readonly occasions = ['Casual', 'Work', 'Formal', 'Sport', 'Evening', 'Beach', 'Home', 'Travel'];

  /** API service. */
  private readonly api = inject(ApiService);

  /** Auth service (preferred city/units). */
  private readonly auth = inject(AuthService);

  /**
   * Loads closet items, cities, outfits, and profile defaults.
   */
  public ngOnInit(): void {
    this.api.listItems().subscribe({
      next: (page) => this.closetItems.set(page.items),
      error: (err: unknown) => this.error.set(this.api.errorMessage(err, this.i18n.labels())),
    });
    this.api.listCities().subscribe({
      next: (cities) => {
        this.cities.set(cities);
        this.cityId = this.auth.profile()?.preferredCityId ?? '';
      },
      error: () => undefined,
    });
    this.reloadOutfits();
    this.auth.loadProfile().subscribe({ error: () => undefined });
  }

  /**
   * Toggles a manual-builder selection.
   * @param itemId item id
   * @param event checkbox change event
   */
  public toggleSelection(itemId: string, event: Event): void {
    const checked = (event.target as HTMLInputElement).checked;
    this.selected[itemId] = checked;
  }

  /**
   * Generates outfits and shows them for swap/plan/publish actions.
   */
  public generate(): void {
    this.busy.set(true);
    this.error.set(null);
    this.message.set(null);
    this.api
      .generateOutfits({
        occasion: this.occasion,
        date: this.date,
        cityId: this.cityId || null,
        count: Number(this.count) || 3,
      })
      .subscribe({
        next: (response) => {
          this.busy.set(false);
          this.generated.set(response.outfits);
          this.reloadOutfits();
          this.auth.loadProfile().subscribe({ error: () => undefined });
        },
        error: (err: unknown) => {
          this.busy.set(false);
          this.error.set(this.api.errorMessage(err, this.i18n.labels()));
        },
      });
  }

  /**
   * Creates a manual outfit from builder selections.
   */
  public createManual(): void {
    this.error.set(null);
    const items = this.closetItems()
      .filter((item) => this.selected[item.id])
      .map((item) => ({ closetItemId: item.id, slot: item.category }));
    if (items.length === 0) {
      this.error.set(this.i18n.codeLabel('validation_failed'));
      return;
    }

    this.api.createOutfit({ items, occasion: this.manualOccasion, season: 'AllSeason' }).subscribe({
      next: () => {
        this.selected = {};
        this.reloadOutfits();
      },
      error: (err: unknown) => this.error.set(this.api.errorMessage(err, this.i18n.labels())),
    });
  }

  /**
   * Handles a swap request from an outfit card (free).
   * @param outfit source outfit (generated or saved)
   * @param outfitItemId membership id
   * @param newClosetItemId replacement item id
   */
  public swap(outfit: OutfitDto, outfitItemId: string, newClosetItemId: string): void {
    this.api.swapOutfitItem(outfit.id, outfitItemId, newClosetItemId).subscribe({
      next: (updated) => {
        this.generated.update((list) => list.map((entry) => (entry.id === updated.id ? updated : entry)));
        this.outfits.update((list) => list.map((entry) => (entry.id === updated.id ? updated : entry)));
      },
      error: (err: unknown) => this.error.set(this.api.errorMessage(err, this.i18n.labels())),
    });
  }

  /**
   * Plans an outfit on a date with the preferred-city weather snapshot.
   * @param action card action payload
   */
  public plan(action: OutfitCardAction): void {
    this.error.set(null);
    this.api
      .createCalendarEntry({
        outfitId: action.outfitId,
        date: action.date,
        kind: 'Planned',
        cityId: this.cityId || this.auth.profile()?.preferredCityId || null,
      })
      .subscribe({
        next: () => this.message.set(`${this.i18n.t('planned')} · ${action.date}`),
        error: (err: unknown) => this.error.set(this.api.errorMessage(err, this.i18n.labels())),
      });
  }

  /**
   * Publishes an outfit.
   * @param action card action payload
   */
  public publish(action: OutfitCardAction): void {
    this.error.set(null);
    this.api.publishPost(action.outfitId, action.caption).subscribe({
      next: () => this.message.set(this.i18n.t('publish')),
      error: (err: unknown) => this.error.set(this.api.errorMessage(err, this.i18n.labels())),
    });
  }

  /**
   * Deletes a saved outfit.
   * @param outfitId outfit id
   */
  public remove(outfitId: string): void {
    this.api.deleteOutfit(outfitId).subscribe({
      next: () => this.reloadOutfits(),
      error: (err: unknown) => this.error.set(this.api.errorMessage(err, this.i18n.labels())),
    });
  }

  /**
   * Reloads saved outfits.
   */
  private reloadOutfits(): void {
    this.api.listOutfits().subscribe({
      next: (page) => this.outfits.set(page.items),
      error: () => undefined,
    });
  }
}
