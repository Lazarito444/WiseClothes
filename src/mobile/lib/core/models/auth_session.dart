import 'package:wiseclothes/core/models/json_helpers.dart';
import 'package:wiseclothes/core/models/user_profile.dart';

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
      accessToken: jsonStr(json, 'accessToken'),
      refreshToken: jsonStr(json, 'refreshToken'),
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
