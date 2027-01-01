import 'package:dio/dio.dart';

import 'problem_details.dart';

enum ApiErrorKind {
  network,
  timeout,
  cancelled,
  unauthorized,
  forbidden,
  notFound,
  conflict,
  validation,
  server,
  unknown,
}

/// A mapped API failure with a stable error code and a user-safe message.
class ApiException implements Exception {
  const ApiException({
    required this.kind,
    required this.code,
    required this.message,
    this.statusCode,
    this.fieldErrors = const {},
  });

  final ApiErrorKind kind;
  final String code;
  final String message;
  final int? statusCode;
  final Map<String, List<String>> fieldErrors;

  bool get isUnauthorized => statusCode == 401;
  bool get isForbidden => statusCode == 403;
  bool get isConflict => statusCode == 409;

  /// True when the session cannot be recovered and the user must sign in again.
  bool get isAuthenticationFailure =>
      statusCode == 400 || statusCode == 401 || statusCode == 403;

  String? fieldError(String field) {
    final values = fieldErrors[field.toLowerCase()];
    if (values == null || values.isEmpty) {
      return null;
    }
    return values.first;
  }

  factory ApiException.fromDioException(DioException error) {
    final existing = error.error;
    if (existing is ApiException) {
      return existing;
    }

    switch (error.type) {
      case DioExceptionType.cancel:
        return const ApiException(
          kind: ApiErrorKind.cancelled,
          code: 'request_cancelled',
          message: 'The request was cancelled.',
        );
      case DioExceptionType.connectionTimeout:
      case DioExceptionType.sendTimeout:
      case DioExceptionType.receiveTimeout:
      case DioExceptionType.transformTimeout:
        return const ApiException(
          kind: ApiErrorKind.timeout,
          code: 'network_timeout',
          message:
              'The request timed out. Check your connection and try again.',
        );
      case DioExceptionType.connectionError:
        return const ApiException(
          kind: ApiErrorKind.network,
          code: 'network_unavailable',
          message: "We couldn't reach the server. Check your connection and try again.",
        );
      case DioExceptionType.badCertificate:
        return const ApiException(
          kind: ApiErrorKind.network,
          code: 'network_unavailable',
          message: "We couldn't reach the server securely. Check your connection and try again.",
        );
      case DioExceptionType.badResponse:
        return _fromResponse(error.response);
      case DioExceptionType.unknown:
        return const ApiException(
          kind: ApiErrorKind.unknown,
          code: 'unexpected_error',
          message: 'Something went wrong. Try again.',
        );
    }
  }

  static ApiException _fromResponse(Response<dynamic>? response) {
    final status = response?.statusCode;
    final rawData = response?.data;
    final problem = rawData is Map<String, dynamic>
        ? ProblemDetails.fromJson(rawData)
        : rawData is Map
        ? ProblemDetails.fromJson(Map<String, dynamic>.from(rawData))
        : null;

    final resolvedStatus = problem?.status ?? status;
    final kind = _kindFor(resolvedStatus);
    final fallbackCode = switch (kind) {
      ApiErrorKind.unauthorized => 'unauthorized',
      ApiErrorKind.forbidden => 'forbidden',
      ApiErrorKind.notFound => 'not_found',
      ApiErrorKind.conflict => 'conflict',
      ApiErrorKind.validation => 'validation_failed',
      ApiErrorKind.server => 'server_error',
      _ => 'http_error',
    };

    final message = _messageFor(kind, problem?.detail, resolvedStatus);

    return ApiException(
      kind: kind,
      code: problem?.code ?? fallbackCode,
      message: message,
      statusCode: resolvedStatus,
      fieldErrors: problem?.errors ?? const {},
    );
  }

  static ApiErrorKind _kindFor(int? status) {
    if (status == null) {
      return ApiErrorKind.unknown;
    }
    if (status == 401) {
      return ApiErrorKind.unauthorized;
    }
    if (status == 403) {
      return ApiErrorKind.forbidden;
    }
    if (status == 404) {
      return ApiErrorKind.notFound;
    }
    if (status == 409) {
      return ApiErrorKind.conflict;
    }
    if (status == 400 || status == 422) {
      return ApiErrorKind.validation;
    }
    if (status >= 500) {
      return ApiErrorKind.server;
    }
    return ApiErrorKind.unknown;
  }

  static String _messageFor(
    ApiErrorKind kind,
    String? serverMessage,
    int? status,
  ) {
    if (serverMessage != null && serverMessage.isNotEmpty) {
      return serverMessage;
    }
    return switch (kind) {
      ApiErrorKind.unauthorized =>
        'Your session has ended. Sign in again to continue.',
      ApiErrorKind.forbidden => "You don't have permission to do that.",
      ApiErrorKind.notFound => "We couldn't find what you were looking for.",
      ApiErrorKind.conflict => 'That action conflicts with existing data.',
      ApiErrorKind.validation => 'Check the details you entered and try again.',
      ApiErrorKind.server => 'The server had a problem. Try again shortly.',
      ApiErrorKind.network || ApiErrorKind.timeout =>
        "We couldn't reach the server. Check your connection and try again.",
      _ => 'Something went wrong. Try again.',
    };
  }

  @override
  String toString() => 'ApiException($code, status: $statusCode): $message';
}
