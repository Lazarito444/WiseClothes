import { ItemImageDto } from './item-image-dto';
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
