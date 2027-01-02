import 'package:dio/dio.dart';
import 'package:flutter/foundation.dart';

/// Development-only request logging. Never writes headers, bodies or query
/// values, so tokens and patient details cannot leak into logs.
class RedactedLogInterceptor extends Interceptor {
  RedactedLogInterceptor({void Function(String message)? log})
    : _log = log ?? debugPrint;

  final void Function(String message) _log;

  @override
  void onRequest(RequestOptions options, RequestInterceptorHandler handler) {
    _log('→ ${options.method} ${options.path}');
    handler.next(options);
  }

  @override
  void onResponse(
    Response<dynamic> response,
    ResponseInterceptorHandler handler,
  ) {
    final options = response.requestOptions;
    _log('← ${response.statusCode} ${options.method} ${options.path}');
    handler.next(response);
  }

  @override
  void onError(DioException err, ErrorInterceptorHandler handler) {
    final options = err.requestOptions;
    final status = err.response?.statusCode;
    if (status != null) {
      _log('✗ $status ${options.method} ${options.path}');
    } else {
      _log('✗ ${err.type.name} ${options.method} ${options.path}');
    }
    handler.next(err);
  }
}
