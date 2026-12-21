import { NgFor, NgIf } from '@angular/common';
import { Component, OnInit, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ApiService } from '../core/api.service';
import { CommunityPostDto, OutfitDto } from '../core/api/api.models';
import { I18nService } from '../core/i18n.service';
import { OutfitCardComponent } from '../shared/outfit-card.component';

/**
 * Community (invite beta, light/read-mostly): feed of published outfits
 * (cutouts only), like/save, and recreate-from-my-closet.
 */
@Component({
  selector: 'app-community-page',
  imports: [FormsModule, NgFor, NgIf, OutfitCardComponent],
  styles: [
    `
      .tabs {
        display: flex;
        gap: 0.5rem;
        margin: 0.8rem 0;
      }
      .actions {
        display: flex;
        gap: 0.5rem;
        flex-wrap: wrap;
        margin-top: 0.6rem;
      }
      .stack {
        display: flex;
        flex-direction: column;
        gap: 1rem;
      }
    `,
  ],
  template: `
    <h1>{{ i18n.t('navCommunity') }}</h1>
    <p *ngIf="error()" class="error">{{ error() }}</p>
    <p *ngIf="message()" class="hint">{{ message() }}</p>
    <div class="tabs">
      <button type="button" [class.primary]="tab() === 'feed'" (click)="showTab('feed')">{{ i18n.t('feedTab') }}</button>
      <button type="button" [class.primary]="tab() === 'saved'" (click)="showTab('saved')">{{ i18n.t('savedTab') }}</button>
    </div>

    <section class="card" *ngIf="recreatedOutfit() as outfit" style="margin-bottom:1rem">
      <h3>{{ i18n.t('recreate') }}</h3>
      <app-outfit-card [outfit]="outfit"></app-outfit-card>
      <p class="hint" *ngIf="unmatched().length > 0">
        {{ i18n.t('recreatedUnmatched') }}:
        <span *ngFor="let slot of unmatched(); let last = last">{{ i18n.codeLabel(slot) }}{{ last ? '' : ', ' }}</span>
      </p>
    </section>

    <div class="stack">
      <article class="card" *ngFor="let post of posts()">
        <strong>{{ post.authorDisplayName }}</strong>
        <p class="hint" *ngIf="post.caption">{{ post.caption }}</p>
        <app-outfit-card [outfit]="post.outfit"></app-outfit-card>
        <div class="actions">
          <button type="button" (click)="toggleLike(post)">{{ i18n.t('like') }} ({{ post.likeCount }})</button>
          <button type="button" (click)="toggleSave(post)">{{ i18n.t('savePost') }}</button>
          <button type="button" class="primary" (click)="recreate(post)">{{ i18n.t('recreate') }}</button>
        </div>
      </article>
    </div>
    <p *ngIf="posts().length === 0" class="hint">{{ i18n.t('noOutfits') }}</p>
  `,
})
export class CommunityPage implements OnInit {
  /** Localization service. */
  public readonly i18n = inject(I18nService);

  /** Active tab. */
  public readonly tab = signal<'feed' | 'saved'>('feed');

  /** Posts on the active tab. */
  public readonly posts = signal<CommunityPostDto[]>([]);

  /** Recreated outfit, when produced. */
  public readonly recreatedOutfit = signal<OutfitDto | null>(null);

  /** Slots that could not be matched when recreating. */
  public readonly unmatched = signal<string[]>([]);

  /** Localized error text. */
  public readonly error = signal<string | null>(null);

  /** Informational message. */
  public readonly message = signal<string | null>(null);

  /** API service. */
  private readonly api = inject(ApiService);

  /**
   * Loads the feed on init.
   */
  public ngOnInit(): void {
    this.loadTab();
  }

  /**
   * Switches tabs and reloads.
   * @param tab feed or saved
   */
  public showTab(tab: 'feed' | 'saved'): void {
    this.tab.set(tab);
    this.loadTab();
  }

  /**
   * Toggles a like and updates the count locally.
   * @param post post to like/unlike
   */
  public toggleLike(post: CommunityPostDto): void {
    this.api.toggleLike(post.id).subscribe({
      next: (result) => {
        this.posts.update((list) =>
          list.map((entry) => (entry.id === post.id ? { ...entry, likeCount: result.count } : entry)),
        );
      },
      error: (err: unknown) => this.error.set(this.api.errorMessage(err, this.i18n.labels())),
    });
  }

  /**
   * Toggles a save; on the saved tab the post disappears when unsaved.
   * @param post post to save/unsave
   */
  public toggleSave(post: CommunityPostDto): void {
    this.api.toggleSave(post.id).subscribe({
      next: (result) => {
        if (this.tab() === 'saved' && !result.active) {
          this.posts.update((list) => list.filter((entry) => entry.id !== post.id));
        } else {
          this.message.set(this.i18n.t('savePost'));
        }
      },
      error: (err: unknown) => this.error.set(this.api.errorMessage(err, this.i18n.labels())),
    });
  }

  /**
   * Recreates a post from the caller's closet and shows the result.
   * @param post source post
   */
  public recreate(post: CommunityPostDto): void {
    this.error.set(null);
    this.api.recreatePost(post.id).subscribe({
      next: (result) => {
        this.recreatedOutfit.set(result.outfit);
        this.unmatched.set(result.unmatchedSlots);
      },
      error: (err: unknown) => this.error.set(this.api.errorMessage(err, this.i18n.labels())),
    });
  }

  /**
   * Reloads the active tab.
   */
  private loadTab(): void {
    this.error.set(null);
    if (this.tab() === 'saved') {
      this.api.communitySaved().subscribe({
        next: (posts) => this.posts.set(posts),
        error: (err: unknown) => this.error.set(this.api.errorMessage(err, this.i18n.labels())),
      });
    } else {
      this.api.communityFeed().subscribe({
        next: (page) => this.posts.set(page.items),
        error: (err: unknown) => this.error.set(this.api.errorMessage(err, this.i18n.labels())),
      });
    }
  }
}
