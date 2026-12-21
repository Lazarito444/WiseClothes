import 'package:wiseclothes/core/models/json_helpers.dart';
import 'package:wiseclothes/core/models/meter_summary.dart';
import 'package:wiseclothes/core/models/outfit.dart';

/// Generation result.
class GenerateResult {
  /// Creates a generation result.
  const GenerateResult({required this.outfits, required this.meters});

  /// Parses a generation response from JSON.
  factory GenerateResult.fromJson(Map<String, dynamic> json) {
    return GenerateResult(
      outfits: jsonObjList(json, 'outfits')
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
