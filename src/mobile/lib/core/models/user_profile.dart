import 'package:wiseclothes/core/models/json_helpers.dart';
import 'package:wiseclothes/core/models/meter_summary.dart';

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
      id: jsonStr(json, 'id'),
      email: jsonStr(json, 'email'),
      displayName: jsonStr(json, 'displayName'),
      locale: jsonStr(json, 'locale'),
      timeZoneId: jsonStr(json, 'timeZoneId'),
      preferredCityId: jsonStrOrNull(json, 'preferredCityId'),
      temperatureUnit: jsonStr(json, 'temperatureUnit'),
      defaultSizeSystem: jsonStr(json, 'defaultSizeSystem'),
      subscriptionTier: jsonStr(json, 'subscriptionTier'),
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
