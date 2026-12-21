import 'dart:async';
import 'dart:convert';
import 'dart:typed_data';

import 'package:http/http.dart' as http;
import 'package:shared_preferences/shared_preferences.dart';
import 'package:wiseclothes/core/api_exception.dart';
import 'package:wiseclothes/core/models.dart';

/// Typed HTTP client for the WiseClothes API.
///
/// Base URL comes from `--dart-define=API_BASE_URL=...` (default
/// http://127.0.0.1:5199; Android emulator against a host API:
/// http://10.0.2.2:5199). Tokens persist in SharedPreferences; a 401
/// triggers one rotating-refresh retry.
class ApiClient {
  /// Creates a client (call [init] before use).
  ApiClient({http.Client? httpClient})
      : _http = httpClient ?? http.Client();

  /// Compile-time API base URL.
  static const String baseUrl = String.fromEnvironment(
    'API_BASE_URL',
    defaultValue: 'http://127.0.0.1:5199',
  );

  final http.Client _http;
  String? _accessToken;
  String? _refreshToken;
  Future<void>? _refreshInFlight;
  final Map<String, Future<Uint8List?>> _imageCache =
      <String, Future<Uint8List?>>{};

  /// Loads persisted tokens.
  Future<void> init() async {
    final SharedPreferences prefs = await SharedPreferences.getInstance();
    _accessToken = prefs.getString('wc.accessToken');
    _refreshToken = prefs.getString('wc.refreshToken');
  }

  /// Whether a session token exists.
  bool get isAuthenticated => _accessToken != null;

  /// Current profile, when loaded by the app shell.
  UserProfile? profile;

  /// Stores a session from an auth response.
  Future<void> _store(AuthSession session) async {
    _accessToken = session.accessToken;
    _refreshToken = session.refreshToken;
    profile = session.user;
    final SharedPreferences prefs = await SharedPreferences.getInstance();
    await prefs.setString('wc.accessToken', session.accessToken);
    await prefs.setString('wc.refreshToken', session.refreshToken);
    await prefs.setString('wc.locale', session.user.locale);
  }

  /// Clears the local session.
  Future<void> clearSession() async {
    _accessToken = null;
    _refreshToken = null;
    profile = null;
    _imageCache.clear();
    final SharedPreferences prefs = await SharedPreferences.getInstance();
    await prefs.remove('wc.accessToken');
    await prefs.remove('wc.refreshToken');
  }

  Map<String, String> _headers({bool auth = true}) {
    return <String, String>{
      'Content-Type': 'application/json',
      if (auth && _accessToken != null)
        'Authorization': 'Bearer $_accessToken',
    };
  }

  String _path(String relative) => '$baseUrl$relative';

  Future<Map<String, dynamic>> _decode(http.Response response) async {
    if (response.statusCode >= 200 && response.statusCode < 300) {
      if (response.body.isEmpty) {
        return <String, dynamic>{};
      }
      final Object? decoded = jsonDecode(response.body);
      if (decoded is Map<String, dynamic>) {
        return decoded;
      }
      return <String, dynamic>{'value': decoded};
    }
    throw _errorFrom(response);
  }

  ApiException _errorFrom(http.Response response) {
    String code = 'validation_failed';
    try {
      final Object? decoded = jsonDecode(response.body);
      if (decoded is Map<String, dynamic>) {
        code = (decoded['code'] as String?) ?? code;
      }
    } on FormatException {
      code = 'validation_failed';
    }
    return ApiException(code, response.statusCode);
  }

  Future<http.Response> _send(
    Future<http.Response> Function(bool refreshed) action, {
    bool allowRefresh = true,
  }) async {
    http.Response response = await action(false);
    if (response.statusCode == 401 && allowRefresh && _refreshToken != null) {
      _refreshInFlight ??= _doRefresh();
      try {
        await _refreshInFlight;
      } finally {
        _refreshInFlight = null;
      }
      response = await action(true);
    }
    return response;
  }

  Future<void> _doRefresh() async {
    final http.Response response = await _http.post(
      Uri.parse(_path('/api/v1/auth/refresh')),
      headers: _headers(auth: false),
      body: jsonEncode(<String, String>{
        'refreshToken': _refreshToken ?? '',
      }),
    );
    if (response.statusCode < 200 || response.statusCode >= 300) {
      await clearSession();
      throw _errorFrom(response);
    }
    final Map<String, dynamic> decoded =
        jsonDecode(response.body) as Map<String, dynamic>;
    await _store(AuthSession.fromJson(decoded));
  }

  Future<Map<String, dynamic>> _get(String relative) async {
    final http.Response response = await _send(
      (_) => _http.get(Uri.parse(_path(relative)), headers: _headers()),
    );
    return _decode(response);
  }

  Future<Map<String, dynamic>> _post(
    String relative,
    Map<String, Object?> body,
  ) async {
    final http.Response response = await _send(
      (_) => _http.post(
        Uri.parse(_path(relative)),
        headers: _headers(),
        body: jsonEncode(body),
      ),
    );
    return _decode(response);
  }

  Future<Map<String, dynamic>> _put(
    String relative,
    Map<String, Object?> body,
  ) async {
    final http.Response response = await _send(
      (_) => _http.put(
        Uri.parse(_path(relative)),
        headers: _headers(),
        body: jsonEncode(body),
      ),
    );
    return _decode(response);
  }

  Future<Map<String, dynamic>> _patch(
    String relative,
    Map<String, Object?> body,
  ) async {
    final http.Response response = await _send(
      (_) => _http.patch(
        Uri.parse(_path(relative)),
        headers: _headers(),
        body: jsonEncode(body),
      ),
    );
    return _decode(response);
  }

  Future<void> _delete(String relative) async {
    final http.Response response = await _send(
      (_) => _http.delete(Uri.parse(_path(relative)), headers: _headers()),
    );
    if (response.statusCode < 200 || response.statusCode >= 300) {
      throw _errorFrom(response);
    }
  }

  /// Registers an account and stores the session.
  Future<AuthSession> register(Map<String, Object?> body) async {
    final http.Response response = await _http.post(
      Uri.parse(_path('/api/v1/auth/register')),
      headers: _headers(auth: false),
      body: jsonEncode(body),
    );
    final Map<String, dynamic> decoded = await _decode(response);
    final AuthSession session = AuthSession.fromJson(decoded);
    await _store(session);
    return session;
  }

  /// Signs in and stores the session.
  Future<AuthSession> login(String email, String password) async {
    final http.Response response = await _http.post(
      Uri.parse(_path('/api/v1/auth/login')),
      headers: _headers(auth: false),
      body: jsonEncode(<String, String>{'email': email, 'password': password}),
    );
    final Map<String, dynamic> decoded = await _decode(response);
    final AuthSession session = AuthSession.fromJson(decoded);
    await _store(session);
    return session;
  }

  /// Signs out (revokes refresh token when possible) and clears locally.
  Future<void> logout() async {
    final String? token = _refreshToken;
    await clearSession();
    if (token == null) {
      return;
    }
    try {
      await _http.post(
        Uri.parse(_path('/api/v1/auth/logout')),
        headers: _headers(auth: false),
        body: jsonEncode(<String, String>{'refreshToken': token}),
      );
    } on Exception {
      // Local sign-out already happened; the server token expires anyway.
    }
  }

  /// Loads the current profile (with meters).
  Future<UserProfile> me() async {
    final Map<String, dynamic> decoded = await _get('/api/v1/me');
    final UserProfile loaded = UserProfile.fromJson(decoded);
    profile = loaded;
    return loaded;
  }

  /// Updates profile preferences.
  Future<UserProfile> updateProfile(Map<String, Object?> body) async {
    final Map<String, dynamic> decoded = await _patch('/api/v1/me', body);
    final UserProfile updated = UserProfile.fromJson(decoded);
    profile = updated;
    return updated;
  }

  /// Gets the meter snapshot.
  Future<MeterSummary> meters() async {
    final Map<String, dynamic> decoded = await _get('/api/v1/me/meters');
    return MeterSummary.fromJson(decoded);
  }

  /// Requests a password-reset email (the API always answers generically).
  Future<void> forgotPassword(String email) async {
    await _post(
      '/api/v1/auth/password/forgot',
      <String, Object?>{'email': email},
    );
  }

  /// Downloads the account export document as raw JSON bytes.
  Future<Uint8List> exportAccount() async {
    final http.Response response = await _send(
      (_) => _http.get(
        Uri.parse(_path('/api/v1/me/export')),
        headers: _headers(),
      ),
    );
    if (response.statusCode < 200 || response.statusCode >= 300) {
      throw _errorFrom(response);
    }
    return response.bodyBytes;
  }

  /// Deletes the account after password re-authentication, then clears the
  /// local session.
  Future<void> deleteAccount(String password) async {
    final http.Response response = await _send(
      (_) => _http.delete(
        Uri.parse(_path('/api/v1/me')),
        headers: _headers(),
        body: jsonEncode(<String, String>{'password': password}),
      ),
    );
    if (response.statusCode < 200 || response.statusCode >= 300) {
      throw _errorFrom(response);
    }
    await clearSession();
  }

  /// Creates a Stripe Checkout session; returns the hosted URL to open.
  Future<String> checkoutPremium() async {
    final Map<String, dynamic> decoded = await _post(
      '/api/v1/me/entitlement/checkout',
      <String, Object?>{},
    );
    return (decoded['url'] as String?) ?? '';
  }

  /// Development-only Premium activation (30 days).
  Future<UserProfile> activatePremiumDev() async {
    final Map<String, dynamic> decoded =
        await _post('/api/v1/me/entitlement/activate', <String, Object?>{});
    final UserProfile updated = UserProfile.fromJson(decoded);
    profile = updated;
    return updated;
  }

  /// Creates an invite code; returns the plaintext code.
  Future<String> createInviteCode() async {
    final Map<String, dynamic> decoded = await _post(
      '/api/v1/me/invite-codes',
      <String, Object?>{'maxUses': 1},
    );
    return (decoded['code'] as String?) ?? '';
  }

  /// Lists selectable weather cities.
  Future<List<WeatherCity>> listCities() async {
    final Map<String, dynamic> decoded = await _get('/api/v1/weather/cities');
    final Object? raw = decoded['value'];
    if (raw is List<Object?>) {
      return raw
          .whereType<Map<String, dynamic>>()
          .map(WeatherCity.fromJson)
          .toList(growable: false);
    }
    return <WeatherCity>[];
  }

  /// Lists closet items (single page of 200 covers the 300 cap with the
  /// confirm/correct flow; server paging is available for later growth).
  Future<List<ClosetItem>> listItems({
    String? category,
    String? occasion,
    bool unconfirmedOnly = false,
  }) async {
    final Map<String, String> query = <String, String>{
      'page': '1',
      'pageSize': '200',
      if (category != null && category.isNotEmpty) 'category': category,
      if (occasion != null && occasion.isNotEmpty) 'occasion': occasion,
      if (unconfirmedOnly) 'unconfirmedOnly': 'true',
    };
    final Uri uri = Uri.parse(_path('/api/v1/items')).replace(
      queryParameters: query,
    );
    final http.Response response = await _send(
      (_) => _http.get(uri, headers: _headers()),
    );
    final Map<String, dynamic> decoded = await _decode(response);
    final Object? raw = decoded['items'];
    if (raw is List<Object?>) {
      return raw
          .whereType<Map<String, dynamic>>()
          .map(ClosetItem.fromJson)
          .toList(growable: false);
    }
    return <ClosetItem>[];
  }

  /// Creates a manually entered item.
  Future<ClosetItem> createItem(Map<String, Object?> tags) async {
    final Map<String, dynamic> decoded = await _post('/api/v1/items', tags);
    return ClosetItem.fromJson(decoded);
  }

  /// Confirms or corrects an item's tags.
  Future<ClosetItem> updateItemTags(String itemId, Map<String, Object?> tags) async {
    final Map<String, dynamic> decoded =
        await _put('/api/v1/items/$itemId/tags', tags);
    return ClosetItem.fromJson(decoded);
  }

  /// Deletes an item.
  Future<void> deleteItem(String itemId) => _delete('/api/v1/items/$itemId');

  /// Fetches authenticated image bytes (cached per URL for the session).
  Future<Uint8List?> imageBytes(String relativeUrl) {
    final Future<Uint8List?>? cached = _imageCache[relativeUrl];
    if (cached != null) {
      return cached;
    }
    final Future<Uint8List?> pending = _loadImage(relativeUrl).then((bytes) {
      if (bytes == null) {
        _imageCache.remove(relativeUrl);
      }
      return bytes;
    });
    _imageCache[relativeUrl] = pending;
    return pending;
  }

  Future<Uint8List?> _loadImage(String relativeUrl) async {
    try {
      final http.Response response = await _send(
        (_) => _http.get(
          Uri.parse(_path(relativeUrl)),
          headers: _headers(),
        ),
      );
      if (response.statusCode < 200 || response.statusCode >= 300) {
        return null;
      }
      return response.bodyBytes;
    } on Exception {
      return null;
    }
  }

  /// Uploads a garment photo for async AI tagging.
  Future<String> createScan(Uint8List bytes, String fileName) async {
    final http.MultipartRequest request = http.MultipartRequest(
      'POST',
      Uri.parse(_path('/api/v1/scans')),
    );
    if (_accessToken != null) {
      request.headers['Authorization'] = 'Bearer $_accessToken';
    }
    request.files.add(
      http.MultipartFile.fromBytes('file', bytes, filename: fileName),
    );
    final http.StreamedResponse streamed = await _sendStreamed(request);
    final http.Response response = await http.Response.fromStream(streamed);
    final Map<String, dynamic> decoded = await _decode(response);
    return (decoded['scanJobId'] as String?) ?? '';
  }

  Future<http.StreamedResponse> _sendStreamed(
    http.MultipartRequest request,
  ) async {
    http.StreamedResponse response = await _http.send(request);
    if (response.statusCode == 401 && _refreshToken != null) {
      _refreshInFlight ??= _doRefresh();
      try {
        await _refreshInFlight;
      } finally {
        _refreshInFlight = null;
      }
      final http.MultipartRequest retry = http.MultipartRequest(
        request.method,
        request.url,
      );
      retry.headers.addAll(request.headers);
      retry.headers['Authorization'] = 'Bearer $_accessToken';
      retry.fields.addAll(request.fields);
      retry.files.addAll(request.files);
      response = await _http.send(retry);
    }
    return response;
  }

  /// Polls a scan job.
  Future<ScanStatus> getScan(String scanJobId) async {
    final Map<String, dynamic> decoded =
        await _get('/api/v1/scans/$scanJobId');
    return ScanStatus.fromJson(decoded);
  }

  /// Lists outfits.
  Future<List<Outfit>> listOutfits() async {
    final Map<String, dynamic> decoded = await _get(
      '/api/v1/outfits?page=1&pageSize=100',
    );
    final Object? raw = decoded['items'];
    if (raw is List<Object?>) {
      return raw
          .whereType<Map<String, dynamic>>()
          .map(Outfit.fromJson)
          .toList(growable: false);
    }
    return <Outfit>[];
  }

  /// Creates a manual outfit.
  Future<Outfit> createOutfit(Map<String, Object?> body) async {
    final Map<String, dynamic> decoded = await _post('/api/v1/outfits', body);
    return Outfit.fromJson(decoded);
  }

  /// Generates outfits (metered per outfit shown).
  Future<GenerateResult> generateOutfits(Map<String, Object?> body) async {
    final Map<String, dynamic> decoded =
        await _post('/api/v1/outfits/generate', body);
    return GenerateResult.fromJson(decoded);
  }

  /// Swaps an outfit item for another item in the same slot (free).
  Future<Outfit> swapOutfitItem(
    String outfitId,
    String outfitItemId,
    String newClosetItemId,
  ) async {
    final Map<String, dynamic> decoded = await _post(
      '/api/v1/outfits/$outfitId/swap',
      <String, Object?>{
        'outfitItemId': outfitItemId,
        'newClosetItemId': newClosetItemId,
      },
    );
    return Outfit.fromJson(decoded);
  }

  /// Deletes an outfit.
  Future<void> deleteOutfit(String outfitId) =>
      _delete('/api/v1/outfits/$outfitId');

  /// Lists calendar entries in a range.
  Future<List<CalendarEntryItem>> listCalendar(String from, String to) async {
    final Map<String, dynamic> decoded =
        await _get('/api/v1/calendar?from=$from&to=$to');
    final Object? raw = decoded['value'];
    if (raw is List<Object?>) {
      return raw
          .whereType<Map<String, dynamic>>()
          .map(CalendarEntryItem.fromJson)
          .toList(growable: false);
    }
    return <CalendarEntryItem>[];
  }

  /// Creates a calendar entry (weather snapshotted server-side).
  Future<CalendarEntryItem> createCalendarEntry(
    Map<String, Object?> body,
  ) async {
    final Map<String, dynamic> decoded =
        await _post('/api/v1/calendar', body);
    return CalendarEntryItem.fromJson(decoded);
  }

  /// Updates a calendar entry (e.g. mark planned as worn).
  Future<CalendarEntryItem> updateCalendarEntry(
    String entryId,
    Map<String, Object?> body,
  ) async {
    final Map<String, dynamic> decoded =
        await _patch('/api/v1/calendar/$entryId', body);
    return CalendarEntryItem.fromJson(decoded);
  }

  /// Deletes a calendar entry.
  Future<void> deleteCalendarEntry(String entryId) =>
      _delete('/api/v1/calendar/$entryId');

  /// Lists the community feed.
  Future<List<CommunityPost>> communityFeed() async {
    final Map<String, dynamic> decoded =
        await _get('/api/v1/community/feed?page=1&pageSize=50');
    final Object? raw = decoded['items'];
    if (raw is List<Object?>) {
      return raw
          .whereType<Map<String, dynamic>>()
          .map(CommunityPost.fromJson)
          .toList(growable: false);
    }
    return <CommunityPost>[];
  }

  /// Lists saved community posts.
  Future<List<CommunityPost>> communitySaved() async {
    final Map<String, dynamic> decoded =
        await _get('/api/v1/community/saved');
    final Object? raw = decoded['value'];
    if (raw is List<Object?>) {
      return raw
          .whereType<Map<String, dynamic>>()
          .map(CommunityPost.fromJson)
          .toList(growable: false);
    }
    return <CommunityPost>[];
  }

  /// Publishes an outfit.
  Future<CommunityPost> publishPost(String outfitId, String caption) async {
    final Map<String, dynamic> decoded = await _post(
      '/api/v1/community/posts',
      <String, Object?>{
        'outfitId': outfitId,
        'caption': caption.isEmpty ? null : caption,
      },
    );
    return CommunityPost.fromJson(decoded);
  }

  /// Toggles a like; returns the new like count.
  Future<int> toggleLike(String postId) async {
    final Map<String, dynamic> decoded =
        await _post('/api/v1/community/posts/$postId/like', <String, Object?>{});
    return (decoded['count'] as num?)?.toInt() ?? 0;
  }

  /// Toggles a save; returns whether the post is now saved.
  Future<bool> toggleSave(String postId) async {
    final Map<String, dynamic> decoded =
        await _post('/api/v1/community/posts/$postId/save', <String, Object?>{});
    return (decoded['active'] as bool?) ?? false;
  }

  /// Recreates a community outfit from the caller's closet.
  Future<(Outfit, List<String>)> recreatePost(String postId) async {
    final Map<String, dynamic> decoded =
        await _post('/api/v1/community/posts/$postId/recreate', <String, Object?>{});
    final Outfit outfit = Outfit.fromJson(
      (decoded['outfit'] as Map<String, dynamic>?) ?? <String, dynamic>{},
    );
    final Object? raw = decoded['unmatchedSlots'];
    final List<String> unmatched = raw is List<Object?>
        ? raw.whereType<String>().toList(growable: false)
        : <String>[];
    return (outfit, unmatched);
  }
}
