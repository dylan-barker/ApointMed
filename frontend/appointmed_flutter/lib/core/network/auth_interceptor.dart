import 'package:dio/dio.dart';

/// Supplies the current access token and performs a single shared refresh.
abstract interface class AuthTokenProvider {
  Future<String?> getAccessToken();

  /// Returns the new access token, or null when the session can no longer be
  /// refreshed. Concurrent callers share one refresh request.
  Future<String?> refreshAccessToken();
}

/// Attaches the bearer token and transparently retries once after a refresh.
class AuthInterceptor extends Interceptor {
  AuthInterceptor({required this.dio, required this.tokenProvider});

  static const String retriedExtraKey = 'appointmed.authRetried';

  final Dio dio;
  final AuthTokenProvider tokenProvider;

  @override
  Future<void> onRequest(
    RequestOptions options,
    RequestInterceptorHandler handler,
  ) async {
    final token = await tokenProvider.getAccessToken();
    if (token != null && token.isNotEmpty) {
      options.headers['Authorization'] = 'Bearer $token';
    }
    handler.next(options);
  }

  @override
  Future<void> onError(
    DioException err,
    ErrorInterceptorHandler handler,
  ) async {
    final status = err.response?.statusCode;
    final alreadyRetried = err.requestOptions.extra[retriedExtraKey] == true;

    if (status != 401 || alreadyRetried) {
      return handler.next(err);
    }

    try {
      final newToken = await tokenProvider.refreshAccessToken();
      if (newToken == null || newToken.isEmpty) {
        return handler.next(err);
      }

      final options = err.requestOptions;
      options.headers = Map<String, dynamic>.from(options.headers)
        ..['Authorization'] = 'Bearer $newToken';
      options.extra = Map<String, dynamic>.from(options.extra)
        ..[retriedExtraKey] = true;

      final response = await dio.fetch<dynamic>(options);
      return handler.resolve(response);
    } on DioException catch (retryError) {
      return handler.next(retryError);
    } catch (error) {
      return handler.reject(
        DioException(
          requestOptions: err.requestOptions,
          error: error,
          type: DioExceptionType.unknown,
        ),
      );
    }
  }
}
