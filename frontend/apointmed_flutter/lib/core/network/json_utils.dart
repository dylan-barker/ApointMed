import '../errors/api_exception.dart';

Map<String, dynamic> decodeMap(dynamic data) {
  if (data is Map) {
    return Map<String, dynamic>.from(data);
  }
  throw const ApiException(
    kind: ApiErrorKind.unknown,
    code: 'invalid_response',
    message: 'The server returned an unexpected response.',
  );
}

List<Map<String, dynamic>> decodeMapList(dynamic data) {
  if (data is List) {
    return data
        .whereType<Map>()
        .map((item) => Map<String, dynamic>.from(item))
        .toList(growable: false);
  }
  throw const ApiException(
    kind: ApiErrorKind.unknown,
    code: 'invalid_response',
    message: 'The server returned an unexpected response.',
  );
}

DateTime parseUtc(String value) => DateTime.parse(value).toUtc();

DateTime? parseUtcOrNull(Object? value) {
  if (value is String && value.isNotEmpty) {
    return DateTime.parse(value).toUtc();
  }
  return null;
}

double parseDouble(Object? value) {
  if (value is num) {
    return value.toDouble();
  }
  return double.parse(value.toString());
}

String parseText(Object? value) => value?.toString() ?? '';

String? parseTextOrNull(Object? value) {
  if (value is String && value.isNotEmpty) {
    return value;
  }
  return null;
}
