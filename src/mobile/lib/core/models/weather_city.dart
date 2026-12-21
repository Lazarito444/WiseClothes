import 'package:wiseclothes/core/models/json_helpers.dart';

/// Selectable weather city.
class WeatherCity {
  /// Creates a weather city.
  const WeatherCity({required this.id, required this.name, required this.countryCode});

  /// Parses a weather city from JSON.
  factory WeatherCity.fromJson(Map<String, dynamic> json) {
    return WeatherCity(
      id: jsonStr(json, 'id'),
      name: jsonStr(json, 'name'),
      countryCode: jsonStr(json, 'countryCode'),
    );
  }

  /// City code.
  final String id;

  /// City name.
  final String name;

  /// ISO country code.
  final String countryCode;
}
