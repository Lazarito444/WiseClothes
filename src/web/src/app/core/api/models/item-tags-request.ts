/**
 * Tag set submitted on confirm/correct or manual creation.
 */
export interface ItemTagsRequest {
  category: string;
  color: string;
  pattern: string;
  season: string;
  occasions: string[];
  fit: string;
  sizeLabel?: string | null;
  sizeSystem: string;
  brand?: string | null;
  notes?: string | null;
}
