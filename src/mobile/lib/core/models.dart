// Immutable API models mirroring contracts/openapi.json.

/// Reads a string field from a JSON map.
String _str(Map<String, dynamic> json, String key) =>
    (json[key] as String?) ?? '';

/// Reads a nullable string field from a JSON map.
String? _strOrNull(Map<String, dynamic> json, String key) =>
    json[key] as String?;

/// Reads a bool field from a JSON map.
bool _bool(Map<String, dynamic> json, String key) =>
    (json[key] as bool?) ?? false;

/// Reads an int field from a JSON map.
int _int(Map<String, dynamic> json, String key) =>
    (json[key] as num?)?.toInt() ?? 0;

/// Reads a nullable double field from a JSON map.
double? _doubleOrNull(Map<String, dynamic> json, String key) =>
    (json[key] as num?)?.toDouble();

/// Reads a string list field from a JSON map.
List<String> _strList(Map<String, dynamic> json, String key) {
  final Object? raw = json[key];
  if (raw is List<Object?>) {
    return raw.whereType<String>().toList();
  }
  return <String>[];
}

/// Reads a nested object list field from a JSON map.
List<Map<String, dynamic>> _objList(
  Map<String, dynamic> json,
  String key,
) {
  final Object? raw = json[key];
  if (raw is List<Object?>) {
    return raw.whereType<Map<String, dynamic>>().toList();
  }
  return <Map<String, dynamic>>[];
}

/// Usage meter snapshot (server-enforced limits).
class MeterSummary {
  /// Creates a meter summary.
  const MeterSummary({
    required this.scansUsedThisMonth,
    required this.scansLimitPerMonth,
    required this.closetItemCount,
    required this.closetLimit,
    required this.generationsUsedThisWeek,
    required this.generationsLimitThisWeek,
    required this.isPremium,
  });

  /// Parses a meter summary from JSON.
  factory MeterSummary.fromJson(Map<String, dynamic> json) {
    return MeterSummary(
      scansUsedThisMonth: _int(json, 'scansUsedThisMonth'),
      scansLimitPerMonth: _int(json, 'scansLimitPerMonth'),
      closetItemCount: _int(json, 'closetItemCount'),
      closetLimit: _int(json, 'closetLimit'),
      generationsUsedThisWeek: _int(json, 'generationsUsedThisWeek'),
      generationsLimitThisWeek: _int(json, 'generationsLimitThisWeek'),
      isPremium: _bool(json, 'isPremium'),
    );
  }

  /// Successfully tagged scans this local month.
  final int scansUsedThisMonth;

  /// Monthly scan limit (300).
  final int scansLimitPerMonth;

  /// Current closet size.
  final int closetItemCount;

  /// Closet limit (300).
  final int closetLimit;

  /// Generated outfits shown this local week.
  final int generationsUsedThisWeek;

  /// Weekly generation limit, or -1 for unlimited (Premium).
  final int generationsLimitThisWeek;

  /// Whether Premium is currently effective.
  final bool isPremium;
}

/// Public user profile.
class UserProfile {
  /// Creates a user profile.
  const UserProfile({
    required this.id,
    required this.email,
    required this.displayName,
    required this.locale,
    required this.timeZoneId,
    required this.preferredCityId,
    required this.temperatureUnit,
    required this.defaultSizeSystem,
    required this.subscriptionTier,
    required this.meters,
  });

  /// Parses a profile from JSON.
  factory UserProfile.fromJson(Map<String, dynamic> json) {
    return UserProfile(
      id: _str(json, 'id'),
      email: _str(json, 'email'),
      displayName: _str(json, 'displayName'),
      locale: _str(json, 'locale'),
      timeZoneId: _str(json, 'timeZoneId'),
      preferredCityId: _strOrNull(json, 'preferredCityId'),
      temperatureUnit: _str(json, 'temperatureUnit'),
      defaultSizeSystem: _str(json, 'defaultSizeSystem'),
      subscriptionTier: _str(json, 'subscriptionTier'),
      meters: MeterSummary.fromJson(
        (json['meters'] as Map<String, dynamic>?) ?? <String, dynamic>{},
      ),
    );
  }

  /// User id.
  final String id;

  /// Email address.
  final String email;

  /// Display name.
  final String displayName;

  /// Locale code (en-US, es, pt-BR).
  final String locale;

  /// IANA time zone id (meter windows use it).
  final String timeZoneId;

  /// Preferred weather city id, if any.
  final String? preferredCityId;

  /// Temperature unit preference (Fahrenheit/Celsius).
  final String temperatureUnit;

  /// Default size system for new items.
  final String defaultSizeSystem;

  /// Server-validated subscription tier.
  final String subscriptionTier;

  /// Current meter snapshot.
  final MeterSummary meters;
}

/// Token pair returned by auth endpoints.
class AuthSession {
  /// Creates an auth session.
  const AuthSession({
    required this.accessToken,
    required this.refreshToken,
    required this.user,
  });

  /// Parses an auth response from JSON.
  factory AuthSession.fromJson(Map<String, dynamic> json) {
    return AuthSession(
      accessToken: _str(json, 'accessToken'),
      refreshToken: _str(json, 'refreshToken'),
      user: UserProfile.fromJson(
        (json['user'] as Map<String, dynamic>?) ?? <String, dynamic>{},
      ),
    );
  }

  /// Short-lived JWT access token (15 minutes).
  final String accessToken;

  /// Rotating refresh token.
  final String refreshToken;

  /// Authenticated profile.
  final UserProfile user;
}

/// One stored image of a closet item.
class ItemImage {
  /// Creates an item image reference.
  const ItemImage({required this.role, required this.url});

  /// Parses an item image from JSON.
  factory ItemImage.fromJson(Map<String, dynamic> json) {
    return ItemImage(role: _str(json, 'role'), url: _str(json, 'url'));
  }

  /// Image role (original/cutout/thumbnail).
  final String role;

  /// API-relative image URL.
  final String url;
}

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
      id: _str(json, 'id'),
      category: _str(json, 'category'),
      color: _str(json, 'color'),
      pattern: _str(json, 'pattern'),
      season: _str(json, 'season'),
      occasions: _strList(json, 'occasions'),
      fit: _str(json, 'fit'),
      sizeLabel: _strOrNull(json, 'sizeLabel'),
      sizeSystem: _str(json, 'sizeSystem'),
      brand: _strOrNull(json, 'brand'),
      hasUnconfirmedTags: _bool(json, 'hasUnconfirmedTags'),
      images: _objList(json, 'images')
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
      outfitItemId: _str(json, 'outfitItemId'),
      closetItemId: _str(json, 'closetItemId'),
      slot: _str(json, 'slot'),
      category: _str(json, 'category'),
      color: _str(json, 'color'),
      cutoutUrl: _strOrNull(json, 'cutoutUrl'),
      thumbnailUrl: _strOrNull(json, 'thumbnailUrl'),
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
      id: _str(json, 'id'),
      title: _strOrNull(json, 'title'),
      source: _str(json, 'source'),
      occasion: _str(json, 'occasion'),
      season: _str(json, 'season'),
      weatherTempMaxC: _doubleOrNull(json, 'weatherTempMaxC'),
      weatherCondition: _strOrNull(json, 'weatherCondition'),
      items: _objList(json, 'items')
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

/// Generation result.
class GenerateResult {
  /// Creates a generation result.
  const GenerateResult({required this.outfits, required this.meters});

  /// Parses a generation response from JSON.
  factory GenerateResult.fromJson(Map<String, dynamic> json) {
    return GenerateResult(
      outfits: _objList(json, 'outfits')
          .map(Outfit.fromJson)
          .toList(growable: false),
      meters: MeterSummary.fromJson(
        (json['meters'] as Map<String, dynamic>?) ?? <String, dynamic>{},
      ),
    );
  }

  /// Generated outfits (each counted against the meter).
  final List<Outfit> outfits;

  /// Meters after counting.
  final MeterSummary meters;
}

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
      id: _str(json, 'id'),
      date: _str(json, 'date'),
      kind: _str(json, 'kind'),
      weatherTempMaxC: _doubleOrNull(json, 'weatherTempMaxC'),
      weatherCondition: _strOrNull(json, 'weatherCondition'),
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
      id: _str(json, 'id'),
      authorDisplayName: _str(json, 'authorDisplayName'),
      caption: _strOrNull(json, 'caption'),
      outfit: Outfit.fromJson(
        (json['outfit'] as Map<String, dynamic>?) ?? <String, dynamic>{},
      ),
      likeCount: _int(json, 'likeCount'),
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

/// Selectable weather city.
class WeatherCity {
  /// Creates a weather city.
  const WeatherCity({required this.id, required this.name, required this.countryCode});

  /// Parses a weather city from JSON.
  factory WeatherCity.fromJson(Map<String, dynamic> json) {
    return WeatherCity(
      id: _str(json, 'id'),
      name: _str(json, 'name'),
      countryCode: _str(json, 'countryCode'),
    );
  }

  /// City code.
  final String id;

  /// City name.
  final String name;

  /// ISO country code.
  final String countryCode;
}

/// Scan job status response.
class ScanStatus {
  /// Creates a scan status.
  const ScanStatus({required this.status, required this.errorCode, required this.item});

  /// Parses a scan status from JSON.
  factory ScanStatus.fromJson(Map<String, dynamic> json) {
    final Object? rawItem = json['item'];
    return ScanStatus(
      status: _str(json, 'status'),
      errorCode: _strOrNull(json, 'errorCode'),
      item: rawItem is Map<String, dynamic>
          ? ClosetItem.fromJson(rawItem)
          : null,
    );
  }

  /// Pending/Processing/Tagged/NeedsRetake/Failed.
  final String status;

  /// Language-neutral retake/error code, if any.
  final String? errorCode;

  /// The tagged item when ready.
  final ClosetItem? item;
}
