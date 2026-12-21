import 'package:wiseclothes/core/models/item_image.dart';
import 'package:wiseclothes/core/models/json_helpers.dart';

/// Closet item with confirmed/suggested tags.
class ClosetItem {
  /// Creates a closet item.
  const ClosetItem({
    required this.id,
    required this.category,
    required this.color,
    required this.pattern,
    required this.season,
    required this.occasions,
    required this.fit,
    required this.sizeLabel,
    required this.sizeSystem,
    required this.brand,
    required this.hasUnconfirmedTags,
    required this.images,
  });

  /// Parses a closet item from JSON.
  factory ClosetItem.fromJson(Map<String, dynamic> json) {
    return ClosetItem(
      id: jsonStr(json, 'id'),
      category: jsonStr(json, 'category'),
      color: jsonStr(json, 'color'),
      pattern: jsonStr(json, 'pattern'),
      season: jsonStr(json, 'season'),
      occasions: jsonStrList(json, 'occasions'),
      fit: jsonStr(json, 'fit'),
      sizeLabel: jsonStrOrNull(json, 'sizeLabel'),
      sizeSystem: jsonStr(json, 'sizeSystem'),
      brand: jsonStrOrNull(json, 'brand'),
      hasUnconfirmedTags: jsonBool(json, 'hasUnconfirmedTags'),
      images: jsonObjList(json, 'images')
          .map(ItemImage.fromJson)
          .toList(growable: false),
    );
  }

  /// Item id.
  final String id;

  /// Garment category code.
  final String category;

  /// Dominant color code.
  final String color;

  /// Pattern code.
  final String pattern;

  /// Season code.
  final String season;

  /// Occasion codes.
  final List<String> occasions;

  /// Fit code.
  final String fit;

  /// Size label, if any.
  final String? sizeLabel;

  /// Size system (US/MX/BR/EU/UK/International).
  final String sizeSystem;

  /// Brand, if any.
  final String? brand;

  /// True while AI tags await confirm/correct.
  final bool hasUnconfirmedTags;

  /// Stored images.
  final List<ItemImage> images;

  /// Returns the URL for an image role, if present.
  String? imageUrl(String role) {
    for (final ItemImage image in images) {
      if (image.role == role) {
        return image.url;
      }
    }
    return null;
  }
}
