import { OutfitDto } from './outfit-dto';
/**
 * Community recreation result.
 */
export interface RecreateResponse {
  outfit: OutfitDto;
  unmatchedSlots: string[];
}
