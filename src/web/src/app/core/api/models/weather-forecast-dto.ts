/**
 * Weather forecast for a city and date (temperatures in Celsius).
 */
export interface WeatherForecastDto {
  cityId: string;
  date: string;
  tempMaxC: number;
  tempMinC: number;
  conditionCode: string;
  source: string;
}
