import { NgFor, NgIf } from '@angular/common';
import { Component, OnInit, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ApiService } from '../core/api.service';
import { CalendarEntryDto, OutfitDto, WeatherCityDto } from '../core/api/api.models';
import { AuthService } from '../core/auth.service';
import { I18nService } from '../core/i18n.service';
import { OutfitCardComponent } from '../shared/outfit-card.component';

/**
 * One month-grid cell.
 */
interface DayCell {
  /** yyyy-MM-dd */
  date: string;
  /** Day of month number. */
  day: number;
  /** Whether the cell belongs to the viewed month. */
  inMonth: boolean;
  /** Entries on that date. */
  entries: CalendarEntryDto[];
}

/**
 * In-app calendar: planned and worn outfits per day with weather snapshots.
 * This is the only calendar in v1 (no external sync).
 */
@Component({
  selector: 'app-calendar-page',
  imports: [FormsModule, NgFor, NgIf, OutfitCardComponent],
  styles: [
    `
      .monthgrid {
        display: grid;
        grid-template-columns: repeat(7, 1fr);
        gap: 0.35rem;
      }
      .cell {
        min-height: 4.2rem;
        border: 1px solid #e3d9c8;
        border-radius: 10px;
        padding: 0.35rem;
        background: #fffdf9;
        cursor: pointer;
        text-align: left;
      }
      .cell.outside {
        opacity: 0.35;
      }
      .cell.selected {
        outline: 2px solid #b3541e;
      }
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
    `,
  ],
  template: `
    <h1>{{ i18n.t('calendarTitle') }}</h1>
    <p *ngIf="error()" class="error">{{ error() }}</p>
    <div class="formgrid">
      <button type="button" (click)="shiftMonth(-1)">‹</button>
      <strong>{{ monthLabel() }}</strong>
      <button type="button" (click)="shiftMonth(1)">›</button>
    </div>

    <div class="monthgrid" style="margin-top:0.8rem">
      <button
        *ngFor="let cell of cells()"
        type="button"
        class="cell"
        [class.outside]="!cell.inMonth"
        [class.selected]="cell.date === selectedDate()"
        (click)="selectDay(cell.date)"
      >
        <strong>{{ cell.day }}</strong>
        <div *ngFor="let entry of cell.entries" class="hint">
          {{ entry.kind === 'Worn' ? i18n.t('worn') : i18n.t('planned') }}
          <span *ngIf="entry.weatherTempMaxC !== null"> · {{ displayTemp(entry.weatherTempMaxC) }}</span>
        </div>
      </button>
    </div>

    <section class="card" style="margin-top:1rem">
      <h2>{{ i18n.t('planOutfit') }} — {{ selectedDate() }}</h2>
      <div class="formgrid">
        <label>
          {{ i18n.t('pickOutfit') }}
          <select [(ngModel)]="formOutfitId">
            <option *ngFor="let outfit of outfits()" [value]="outfit.id">
              {{ outfit.title ?? i18n.codeLabel(outfit.source) }} · {{ i18n.codeLabel(outfit.occasion) }}
            </option>
          </select>
        </label>
        <label>
          {{ i18n.t('planned') }}/{{ i18n.t('worn') }}
          <select [(ngModel)]="formKind">
            <option value="Planned">{{ i18n.t('planned') }}</option>
            <option value="Worn">{{ i18n.t('worn') }}</option>
          </select>
        </label>
        <label>
          {{ i18n.t('pickCity') }}
          <select [(ngModel)]="formCityId">
            <option value="">{{ i18n.t('noCity') }}</option>
            <option *ngFor="let city of cities()" [value]="city.id">{{ city.name }}, {{ city.countryCode }}</option>
          </select>
        </label>
        <button type="button" class="primary" (click)="createEntry()">{{ i18n.t('save') }}</button>
      </div>
    </section>

    <div *ngFor="let entry of entriesFor(selectedDate())" class="card" style="margin-top:0.8rem">
      <strong>{{ entry.kind === 'Worn' ? i18n.t('worn') : i18n.t('planned') }}</strong>
      <span *ngIf="entry.weatherTempMaxC !== null" class="hint">
        · {{ displayTemp(entry.weatherTempMaxC) }} {{ i18n.codeLabel(entry.weatherCondition ?? '') }}
      </span>
      <app-outfit-card [outfit]="entry.outfit"></app-outfit-card>
      <button type="button" (click)="markWorn(entry)" *ngIf="entry.kind === 'Planned'">{{ i18n.t('worn') }}</button>
      <button type="button" class="ghost" (click)="remove(entry.id)">{{ i18n.t('deleteItem') }}</button>
    </div>
  `,
})
export class CalendarPage implements OnInit {
  /** Localization service. */
  public readonly i18n = inject(I18nService);

  /** Entries in the viewed range. */
  public readonly entries = signal<CalendarEntryDto[]>([]);

  /** User's outfits for the create form. */
  public readonly outfits = signal<OutfitDto[]>([]);

  /** Weather cities. */
  public readonly cities = signal<WeatherCityDto[]>([]);

  /** Viewed year. */
  public readonly viewYear = signal(new Date().getFullYear());

  /** Viewed month (1-12). */
  public readonly viewMonth = signal(new Date().getMonth() + 1);

  /** Selected date (yyyy-MM-dd). */
  public readonly selectedDate = signal(new Date().toISOString().slice(0, 10));

  /** Create-form outfit id. */
  public formOutfitId = '';

  /** Create-form kind. */
  public formKind = 'Planned';

  /** Create-form city id. */
  public formCityId = '';

  /** Localized error text. */
  public readonly error = signal<string | null>(null);

  /** API service. */
  private readonly api = inject(ApiService);

  /** Auth service (unit preference / preferred city). */
  private readonly auth = inject(AuthService);

  /**
   * Loads entries, outfits, cities, and profile defaults.
   */
  public ngOnInit(): void {
    this.reload();
    this.api.listOutfits().subscribe({
      next: (page) => {
        this.outfits.set(page.items);
        this.formOutfitId = page.items[0]?.id ?? '';
      },
      error: () => undefined,
    });
    this.api.listCities().subscribe({
      next: (cities) => {
        this.cities.set(cities);
        this.formCityId = this.auth.profile()?.preferredCityId ?? '';
      },
      error: () => undefined,
    });
    this.auth.loadProfile().subscribe({ error: () => undefined });
  }

  /**
   * Label for the viewed month.
   * @returns localized month label
   */
  public monthLabel(): string {
    const date = new Date(this.viewYear(), this.viewMonth() - 1, 1);
    return new Intl.DateTimeFormat(this.i18n.locale(), { month: 'long', year: 'numeric' }).format(date);
  }

  /**
   * Builds the 42-cell month grid (weeks starting Monday).
   * @returns day cells
   */
  public cells(): DayCell[] {
    const year = this.viewYear();
    const month = this.viewMonth();
    const first = new Date(year, month - 1, 1);
    const offset = (first.getDay() + 6) % 7;
    const start = new Date(year, month - 1, 1 - offset);
    const result: DayCell[] = [];
    for (let index = 0; index < 42; index++) {
      const day = new Date(start.getFullYear(), start.getMonth(), start.getDate() + index);
      const iso = toIsoDate(day);
      result.push({
        date: iso,
        day: day.getDate(),
        inMonth: day.getMonth() === month - 1,
        entries: this.entries().filter((entry) => entry.date === iso),
      });
    }

    return result;
  }

  /**
   * Entries for one date.
   * @param date yyyy-MM-dd
   * @returns matching entries
   */
  public entriesFor(date: string): CalendarEntryDto[] {
    return this.entries().filter((entry) => entry.date === date);
  }

  /**
   * Selects a day in the grid.
   * @param date yyyy-MM-dd
   */
  public selectDay(date: string): void {
    this.selectedDate.set(date);
  }

  /**
   * Moves the viewed month and reloads its entries.
   * @param delta months to shift
   */
  public shiftMonth(delta: number): void {
    const next = new Date(this.viewYear(), this.viewMonth() - 1 + delta, 1);
    this.viewYear.set(next.getFullYear());
    this.viewMonth.set(next.getMonth() + 1);
    this.reload();
  }

  /**
   * Creates an entry for the selected date.
   */
  public createEntry(): void {
    if (!this.formOutfitId) {
      this.error.set(this.i18n.codeLabel('validation_failed'));
      return;
    }

    this.error.set(null);
    this.api
      .createCalendarEntry({
        outfitId: this.formOutfitId,
        date: this.selectedDate(),
        kind: this.formKind,
        cityId: this.formCityId || null,
      })
      .subscribe({
        next: () => this.reload(),
        error: (err: unknown) => this.error.set(this.api.errorMessage(err, this.i18n.labels())),
      });
  }

  /**
   * Marks a planned entry as worn.
   * @param entry calendar entry
   */
  public markWorn(entry: CalendarEntryDto): void {
    this.api.updateCalendarEntry(entry.id, { kind: 'Worn' }).subscribe({
      next: () => this.reload(),
      error: (err: unknown) => this.error.set(this.api.errorMessage(err, this.i18n.labels())),
    });
  }

  /**
   * Deletes an entry.
   * @param entryId entry id
   */
  public remove(entryId: string): void {
    this.api.deleteCalendarEntry(entryId).subscribe({
      next: () => this.reload(),
      error: (err: unknown) => this.error.set(this.api.errorMessage(err, this.i18n.labels())),
    });
  }

  /**
   * Formats a Celsius snapshot in the user's preferred unit.
   * @param celsius temperature in Celsius
   * @returns display string
   */
  public displayTemp(celsius: number): string {
    const unit = this.auth.profile()?.temperatureUnit ?? 'Fahrenheit';
    return unit === 'Celsius' ? `${Math.round(celsius)}°C` : `${Math.round((celsius * 9) / 5 + 32)}°F`;
  }

  /**
   * Reloads entries for the viewed month range.
   */
  private reload(): void {
    const year = this.viewYear();
    const month = this.viewMonth();
    const from = new Date(Date.UTC(year, month - 1, 1));
    const to = new Date(Date.UTC(year, month, 0));
    this.api.listCalendar(toIsoDate(from), toIsoDate(to)).subscribe({
      next: (entries) => this.entries.set(entries),
      error: (err: unknown) => this.error.set(this.api.errorMessage(err, this.i18n.labels())),
    });
  }
}

/**
 * Formats a Date as yyyy-MM-dd in local time.
 * @param date date value
 * @returns ISO date string
 */
function toIsoDate(date: Date): string {
  const month = String(date.getMonth() + 1).padStart(2, '0');
  const day = String(date.getDate()).padStart(2, '0');
  return `${date.getFullYear()}-${month}-${day}`;
}
