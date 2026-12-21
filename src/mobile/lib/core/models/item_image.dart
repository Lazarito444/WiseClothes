import 'package:wiseclothes/core/models/json_helpers.dart';

/// One stored image of a closet item.
class ItemImage {
  /// Creates an item image reference.
  const ItemImage({required this.role, required this.url});

  /// Parses an item image from JSON.
  factory ItemImage.fromJson(Map<String, dynamic> json) {
    return ItemImage(role: jsonStr(json, 'role'), url: jsonStr(json, 'url'));
  }

  /// Image role (original/cutout/thumbnail).
  final String role;

  /// API-relative image URL.
  final String url;
}
