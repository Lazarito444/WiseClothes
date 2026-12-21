import 'package:wiseclothes/core/models/closet_item.dart';
import 'package:wiseclothes/core/models/json_helpers.dart';

/// Scan job status response.
class ScanStatus {
  /// Creates a scan status.
  const ScanStatus({required this.status, required this.errorCode, required this.item});

  /// Parses a scan status from JSON.
  factory ScanStatus.fromJson(Map<String, dynamic> json) {
    final Object? rawItem = json['item'];
    return ScanStatus(
      status: jsonStr(json, 'status'),
      errorCode: jsonStrOrNull(json, 'errorCode'),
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
