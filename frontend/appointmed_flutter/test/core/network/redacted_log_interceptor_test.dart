import 'package:appointmed_flutter/app/config/app_config.dart';
import 'package:appointmed_flutter/core/network/dio_factory.dart';
import 'package:appointmed_flutter/core/network/redacted_log_interceptor.dart';
import 'package:dio/dio.dart';
import 'package:flutter_test/flutter_test.dart';

import '../../support/fake_http_adapter.dart';

void main() {
  test(
    'development logging never writes tokens, bodies or query values',
    () async {
      final messages = <String>[];
      final dio = Dio(BaseOptions(baseUrl: 'http://localhost:5080'))
        ..interceptors.add(RedactedLogInterceptor(log: messages.add))
        ..httpClientAdapter = FakeHttpAdapter(
          (options) => jsonResponse({'ok': true}),
        );

      await dio.post<dynamic>(
        '/api/auth/login',
        queryParameters: {'secret': 'query-secret'},
        data: {
          'email': 'patient@example.com',
          'password': 'super-secret-password',
        },
        options: Options(headers: {'Authorization': 'Bearer secret-token'}),
      );

      expect(messages, [
        '→ POST /api/auth/login',
        '← 200 POST /api/auth/login',
      ]);
      final combined = messages.join('\n');
      expect(combined, isNot(contains('super-secret-password')));
      expect(combined, isNot(contains('secret-token')));
      expect(combined, isNot(contains('patient@example.com')));
      expect(combined, isNot(contains('query-secret')));
    },
  );

  test('logs failures with status or Dio error type only', () async {
    final messages = <String>[];
    final dio = Dio(BaseOptions(baseUrl: 'http://localhost:5080'))
      ..interceptors.add(RedactedLogInterceptor(log: messages.add))
      ..httpClientAdapter = FakeHttpAdapter(
        (options) => problemResponse(
          status: 401,
          code: 'invalid_credentials',
          detail: 'The email or password is incorrect.',
        ),
      );

    await expectLater(
      dio.post<dynamic>(
        '/api/auth/login',
        data: {'email': 'patient@example.com', 'password': 'wrong-password'},
      ),
      throwsA(isA<DioException>()),
    );

    expect(messages, ['→ POST /api/auth/login', '✗ 401 POST /api/auth/login']);
  });

  test('dev factory adds the redacted logger and other builds do not', () {
    final dev = createBaseDio(
      AppConfig(
        environment: AppEnvironment.dev,
        apiBaseUrl: Uri.parse('http://localhost:5080'),
      ),
    );
    final production = createBaseDio(
      AppConfig(
        environment: AppEnvironment.production,
        apiBaseUrl: Uri.parse('https://api.example.com'),
      ),
    );

    expect(dev.interceptors.whereType<RedactedLogInterceptor>(), hasLength(1));
    expect(
      production.interceptors.whereType<RedactedLogInterceptor>(),
      isEmpty,
    );
  });
}
