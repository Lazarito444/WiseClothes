import { NgIf } from '@angular/common';
import { Component, Input, OnChanges, inject, signal } from '@angular/core';
import { ApiService } from '../core/api.service';

/**
 * Renders an API image that requires the Authorization header by fetching
 * it as a blob and assigning an object URL. Falls back to a color swatch
 * placeholder when the item has no photo (manual entries, seed data).
 */
@Component({
  selector: 'app-item-image',
  imports: [NgIf],
  styles: [
    `
      .thumb {
        width: 100%;
        aspect-ratio: 4 / 3;
        object-fit: cover;
        border-radius: 12px;
        background: #efe6da;
        display: block;
      }
      .placeholder {
        width: 100%;
        aspect-ratio: 4 / 3;
        border-radius: 12px;
        background: repeating-linear-gradient(45deg, #efe6da, #efe6da 10px, #e7dbc8 10px, #e7dbc8 20px);
        display: flex;
        align-items: center;
        justify-content: center;
        color: #8a7a5f;
        font-size: 0.8rem;
        font-weight: 600;
        letter-spacing: 0.08em;
        text-transform: uppercase;
      }
    `,
  ],
  template: `
    <img *ngIf="objectUrl() as src" class="thumb" [src]="src" [alt]="alt" loading="lazy" />
    <div *ngIf="!objectUrl()" class="placeholder" aria-hidden="true">{{ placeholder }}</div>
  `,
})
export class ItemImageComponent implements OnChanges {
  /** API-relative image URL, or null for no image. */
  @Input() public url: string | null = null;

  /** Alternative text. */
  @Input() public alt = '';

  /** Placeholder text when no image exists. */
  @Input() public placeholder = 'WiseClothes';

  /** Loaded blob object URL. */
  public readonly objectUrl = signal<string | null>(null);

  /** HTTP/image service. */
  private readonly api = inject(ApiService);

  /**
   * Reloads the image whenever the URL input changes.
   */
  public ngOnChanges(): void {
    this.objectUrl.set(null);
    const url = this.url;
    if (!url) {
      return;
    }

    void this.api
      .imageObjectUrl(url)
      .then((objectUrl) => {
        if (this.url === url) {
          this.objectUrl.set(objectUrl);
        }
      })
      .catch(() => {
        if (this.url === url) {
          this.objectUrl.set(null);
        }
      });
  }
}
