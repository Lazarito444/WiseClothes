import { OutfitItemDto } from './outfit-item-dto';
/**
 * Outfit with items and optional weather snapshot.
 */
export interface OutfitDto {
  id: string;
  title: string | null;
  source: string;
  occasion: string;
  season: string;
  weatherCityId: string | null;
  weatherDate: string | null;
  weatherTempMaxC: number | null;
  weatherCondition: string | null;
  items: OutfitItemDto[];
  createdAtUtc: string;
}
