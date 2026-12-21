import 'package:wiseclothes/core/models/json_helpers.dart';
import 'package:wiseclothes/core/models/outfit_item_ref.dart';

/// Outfit with items and optional weather snapshot.
class Outfit {
  /// Creates an outfit.
  const Outfit({
    required this.id,
    required this.title,
    required this.source,
    required this.occasion,
    required this.season,
    required this.weatherTempMaxC,
    required this.weatherCondition,
    required this.items,
  });

  /// Parses an outfit from JSON.
  factory Outfit.fromJson(Map<String, dynamic> json) {
    return Outfit(
      id: jsonStr(json, 'id'),
      title: jsonStrOrNull(json, 'title'),
      source: jsonStr(json, 'source'),
      occasion: jsonStr(json, 'occasion'),
      season: jsonStr(json, 'season'),
      weatherTempMaxC: jsonDoubleOrNull(json, 'weatherTempMaxC'),
      weatherCondition: jsonStrOrNull(json, 'weatherCondition'),
      items: jsonObjList(json, 'items')
          .map(OutfitItemRef.fromJson)
          .toList(growable: false),
    );
  }

  /// Outfit id.
  final String id;

  /// Title, if any.
  final String? title;

  /// AiGenerated/Manual/CommunityRecreated.
  final String source;

  /// Occasion code.
  final String occasion;

  /// Season code.
  final String season;

  /// Snapshotted daytime high in Celsius, if any.
  final double? weatherTempMaxC;

  /// Snapshotted condition code, if any.
  final String? weatherCondition;

  /// Outfit items.
  final List<OutfitItemRef> items;
}
