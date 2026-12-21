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
