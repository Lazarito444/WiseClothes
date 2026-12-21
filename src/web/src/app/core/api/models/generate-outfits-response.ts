import { MeterSummary } from './meter-summary';
import { OutfitDto } from './outfit-dto';
import { WeatherForecastDto } from './weather-forecast-dto';
/**
 * Generation result with meters after counting.
 */
export interface GenerateOutfitsResponse {
  outfits: OutfitDto[];
  weather: WeatherForecastDto | null;
  meters: MeterSummary;
}
