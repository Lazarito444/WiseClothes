import 'package:wiseclothes/core/models/json_helpers.dart';
import 'package:wiseclothes/core/models/outfit.dart';

/// Community feed post.
class CommunityPost {
  /// Creates a community post.
  const CommunityPost({
    required this.id,
    required this.authorDisplayName,
    required this.caption,
    required this.outfit,
    required this.likeCount,
  });

  /// Parses a community post from JSON.
  factory CommunityPost.fromJson(Map<String, dynamic> json) {
    return CommunityPost(
      id: jsonStr(json, 'id'),
      authorDisplayName: jsonStr(json, 'authorDisplayName'),
      caption: jsonStrOrNull(json, 'caption'),
      outfit: Outfit.fromJson(
        (json['outfit'] as Map<String, dynamic>?) ?? <String, dynamic>{},
      ),
      likeCount: jsonInt(json, 'likeCount'),
    );
  }

  /// Post id.
  final String id;

  /// Author display name.
  final String authorDisplayName;

  /// Caption, if any.
  final String? caption;

  /// Published outfit (cutout URLs only).
  final Outfit outfit;

  /// Like count.
  final int likeCount;

  /// Copy with an updated like count (toggle results).
  CommunityPost withLikeCount(int count) {
    return CommunityPost(
      id: id,
      authorDisplayName: authorDisplayName,
      caption: caption,
      outfit: outfit,
      likeCount: count,
    );
  }
}
