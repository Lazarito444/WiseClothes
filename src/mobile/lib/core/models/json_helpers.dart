// Shared JSON readers, one top-level function per helper.

/// Reads a string field from a JSON map.
String jsonStr(Map<String, dynamic> json, String key) =>
    (json[key] as String?) ?? '';

/// Reads a nullable string field from a JSON map.
String? jsonStrOrNull(Map<String, dynamic> json, String key) =>
    json[key] as String?;

/// Reads a bool field from a JSON map.
bool jsonBool(Map<String, dynamic> json, String key) =>
    (json[key] as bool?) ?? false;

/// Reads an int field from a JSON map.
int jsonInt(Map<String, dynamic> json, String key) =>
    (json[key] as num?)?.toInt() ?? 0;

/// Reads a nullable double field from a JSON map.
double? jsonDoubleOrNull(Map<String, dynamic> json, String key) =>
    (json[key] as num?)?.toDouble();

/// Reads a string list field from a JSON map.
List<String> jsonStrList(Map<String, dynamic> json, String key) {
  final Object? raw = json[key];
  if (raw is List<Object?>) {
    return raw.whereType<String>().toList();
  }
  return <String>[];
}

/// Reads a nested object list field from a JSON map.
List<Map<String, dynamic>> jsonObjList(
  Map<String, dynamic> json,
  String key,
) {
  final Object? raw = json[key];
  if (raw is List<Object?>) {
    return raw.whereType<Map<String, dynamic>>().toList();
  }
  return <Map<String, dynamic>>[];
}
