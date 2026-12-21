import 'dart:typed_data';

import 'package:material_ui/material_ui.dart';
import 'package:wiseclothes/core/api_client.dart';

/// Authenticated closet/outfit image with a swatch placeholder.
///
/// API image endpoints require the bearer token, so bytes are fetched
/// through [ApiClient] and rendered with [Image.memory].
class AuthenticatedItemImage extends StatelessWidget {
  /// Creates an authenticated item image.
  const AuthenticatedItemImage({
    required this.url,
    required this.placeholder,
    required this.api,
    super.key,
  });

  /// API-relative image URL, or null for no image.
  final String? url;

  /// Placeholder label (localized category) shown without an image.
  final String placeholder;

  /// API client used to fetch bytes.
  final ApiClient api;

  @override
  Widget build(BuildContext context) {
    final String? target = url;
    if (target == null || target.isEmpty) {
      return _placeholder();
    }
    return FutureBuilder<Uint8List?>(
      future: api.imageBytes(target),
      builder: (BuildContext context, AsyncSnapshot<Uint8List?> snapshot) {
        final Uint8List? bytes = snapshot.data;
        if (bytes == null || bytes.isEmpty) {
          return _placeholder();
        }
        return ClipRRect(
          borderRadius: BorderRadius.circular(12),
          child: Image.memory(
            bytes,
            fit: BoxFit.cover,
            width: double.infinity,
            height: 110,
            errorBuilder: (
              BuildContext context,
              Object error,
              StackTrace? stack,
            ) {
              return _placeholder();
            },
          ),
        );
      },
    );
  }

  Widget _placeholder() {
    return Container(
      height: 110,
      decoration: BoxDecoration(
        color: const Color(0xFFEEE3D0),
        borderRadius: BorderRadius.circular(12),
      ),
      alignment: Alignment.center,
      child: Text(
        placeholder.toUpperCase(),
        style: const TextStyle(
          color: Color(0xFF8A7A5F),
          fontWeight: FontWeight.w600,
          fontSize: 11,
          letterSpacing: 1.2,
        ),
      ),
    );
  }
}
