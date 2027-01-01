import 'package:dio/dio.dart';

import '../../app/config/app_config.dart';
import 'redacted_log_interceptor.dart';

Dio createBaseDio(AppConfig config) {
  final dio = Dio(
    BaseOptions(
      baseUrl: config.apiBaseUrl.toString(),
      connectTimeout: const Duration(seconds: 15),
      receiveTimeout: const Duration(seconds: 30),
      sendTimeout: const Duration(seconds: 30),
      headers: const {
        'Accept': 'application/json',
        'Content-Type': 'application/json',
      },
      responseType: ResponseType.json,
    ),
  );

  if (config.environment == AppEnvironment.dev) {
    dio.interceptors.add(RedactedLogInterceptor());
  }

  return dio;
}
