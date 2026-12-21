import 'package:wiseclothes/core/models/json_helpers.dart';

/// One item inside an outfit.
class OutfitItemRef {
  /// Creates an outfit item reference.
  const OutfitItemRef({
    required this.outfitItemId,
    required this.closetItemId,
    required this.slot,
    required this.category,
    required this.color,
    required this.cutoutUrl,
    required this.thumbnailUrl,
  });

  /// Parses an outfit item from JSON.
  factory OutfitItemRef.fromJson(Map<String, dynamic> json) {
    return OutfitItemRef(
      outfitItemId: jsonStr(json, 'outfitItemId'),
      closetItemId: jsonStr(json, 'closetItemId'),
      slot: jsonStr(json, 'slot'),
      category: jsonStr(json, 'category'),
      color: jsonStr(json, 'color'),
      cutoutUrl: jsonStrOrNull(json, 'cutoutUrl'),
      thumbnailUrl: jsonStrOrNull(json, 'thumbnailUrl'),
    );
  }

  /// Membership id (used for swaps).
  final String outfitItemId;

  /// Closet item id.
  final String closetItemId;

  /// Garment slot.
  final String slot;

  /// Item category.
  final String category;

  /// Item color.
  final String color;

  /// Cutout image URL, if any.
  final String? cutoutUrl;

  /// Thumbnail image URL, if any.
  final String? thumbnailUrl;
}
