import { OutfitDto } from './outfit-dto';
/**
 * Calendar entry with its outfit.
 */
export interface CalendarEntryDto {
  id: string;
  date: string;
  kind: string;
  notes: string | null;
  weatherCityId: string | null;
  weatherTempMaxC: number | null;
  weatherCondition: string | null;
  outfit: OutfitDto;
}
