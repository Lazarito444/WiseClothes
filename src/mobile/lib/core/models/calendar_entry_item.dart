import 'package:wiseclothes/core/models/json_helpers.dart';
import 'package:wiseclothes/core/models/outfit.dart';

/// Calendar entry with its outfit.
class CalendarEntryItem {
  /// Creates a calendar entry.
  const CalendarEntryItem({
    required this.id,
    required this.date,
    required this.kind,
    required this.weatherTempMaxC,
    required this.weatherCondition,
    required this.outfit,
  });

  /// Parses a calendar entry from JSON.
  factory CalendarEntryItem.fromJson(Map<String, dynamic> json) {
    return CalendarEntryItem(
      id: jsonStr(json, 'id'),
      date: jsonStr(json, 'date'),
      kind: jsonStr(json, 'kind'),
      weatherTempMaxC: jsonDoubleOrNull(json, 'weatherTempMaxC'),
      weatherCondition: jsonStrOrNull(json, 'weatherCondition'),
      outfit: Outfit.fromJson(
        (json['outfit'] as Map<String, dynamic>?) ?? <String, dynamic>{},
      ),
    );
  }

  /// Entry id.
  final String id;

  /// Calendar date (yyyy-MM-dd).
  final String date;

  /// Planned or Worn.
  final String kind;

  /// Snapshotted daytime high in Celsius, if any.
  final double? weatherTempMaxC;

  /// Snapshotted condition code, if any.
  final String? weatherCondition;

  /// The outfit for that day.
  final Outfit outfit;
}
