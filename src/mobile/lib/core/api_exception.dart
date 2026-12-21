/// API failure carrying the server's language-neutral error code.
class ApiException implements Exception {
  /// Creates an API exception.
  const ApiException(this.code, this.statusCode);

  /// Language-neutral error code (clients localize it).
  final String code;

  /// HTTP status code.
  final int statusCode;

  @override
  String toString() => 'ApiException($code, $statusCode)';
}
