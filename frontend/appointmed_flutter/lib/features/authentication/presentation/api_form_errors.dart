import '../../../core/errors/api_exception.dart';

/// Splits an API failure into field errors and a banner message.
class ApiFormErrors {
  const ApiFormErrors({this.banner, this.fields = const {}});

  final String? banner;
  final Map<String, String> fields;

  static ApiFormErrors fromException(
    ApiException error, {
    required Set<String> knownFields,
  }) {
    final mapped = <String, String>{};
    String? banner;

    for (final entry in error.fieldErrors.entries) {
      final key = entry.key.toLowerCase();
      final first = entry.value.isEmpty ? null : entry.value.first;
      if (first == null) {
        continue;
      }
      if (knownFields.contains(key)) {
        mapped.putIfAbsent(key, () => first);
      } else if (key == 'request' || key == '') {
        banner ??= first;
      }
    }

    if (error.code == 'email_already_registered' &&
        knownFields.contains('email')) {
      mapped.putIfAbsent('email', () => error.message);
    }

    if (mapped.isEmpty && banner == null) {
      banner = error.message;
    }

    return ApiFormErrors(banner: banner, fields: mapped);
  }
}
