/// RFC 7807 ProblemDetails payload returned by the API.
class ProblemDetails {
  const ProblemDetails({
    this.status,
    this.title,
    this.detail,
    this.code,
    this.errors = const {},
  });

  final int? status;
  final String? title;
  final String? detail;
  final String? code;
  final Map<String, List<String>> errors;

  factory ProblemDetails.fromJson(Map<String, dynamic> json) {
    final rawErrors = json['errors'];
    final errors = <String, List<String>>{};

    if (rawErrors is Map) {
      for (final entry in rawErrors.entries) {
        final key = entry.key.toString().toLowerCase();
        final value = entry.value;
        if (value is List) {
          final messages = value
              .map((item) => item?.toString() ?? '')
              .where((message) => message.isNotEmpty)
              .toList(growable: false);
          if (messages.isNotEmpty) {
            errors[key] = messages;
          }
        } else if (value is String && value.isNotEmpty) {
          errors[key] = [value];
        }
      }
    }

    return ProblemDetails(
      status: json['status'] is int ? json['status'] as int : null,
      title: _stringOrNull(json['title']),
      detail: _stringOrNull(json['detail']),
      code: _stringOrNull(json['code']),
      errors: errors,
    );
  }

  static String? _stringOrNull(Object? value) {
    if (value is String && value.trim().isNotEmpty) {
      return value.trim();
    }
    return null;
  }
}
