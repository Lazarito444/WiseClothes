import 'package:wiseclothes/core/models/json_helpers.dart';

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
      scansUsedThisMonth: jsonInt(json, 'scansUsedThisMonth'),
      scansLimitPerMonth: jsonInt(json, 'scansLimitPerMonth'),
      closetItemCount: jsonInt(json, 'closetItemCount'),
      closetLimit: jsonInt(json, 'closetLimit'),
      generationsUsedThisWeek: jsonInt(json, 'generationsUsedThisWeek'),
      generationsLimitThisWeek: jsonInt(json, 'generationsLimitThisWeek'),
      isPremium: jsonBool(json, 'isPremium'),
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
