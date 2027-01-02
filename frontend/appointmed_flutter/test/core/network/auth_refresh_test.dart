import 'dart:async';

import 'package:appointmed_flutter/app/config/app_config.dart';
import 'package:appointmed_flutter/core/network/api_client.dart';
import 'package:appointmed_flutter/core/network/auth_interceptor.dart';
import 'package:appointmed_flutter/core/network/dio_factory.dart';
import 'package:appointmed_flutter/core/storage/token_storage.dart';
import 'package:appointmed_flutter/features/authentication/data/session_coordinator.dart';
import 'package:dio/dio.dart';
import 'package:flutter_test/flutter_test.dart';

import '../../support/fake_http_adapter.dart';

final _config = AppConfig(
  environment: AppEnvironment.staging,
  apiBaseUrl: Uri(scheme: 'https', host: 'api.example.com'),
);

class _Harness {
  _Harness({
    required this.storage,
    required this.coordinator,
    required this.authorizedDio,
    required this.publicAdapter,
    required this.authorizedAdapter,
  });

  final InMemoryTokenStorage storage;
  final SessionCoordinator coordinator;
  final Dio authorizedDio;
  final FakeHttpAdapter publicAdapter;
  final FakeHttpAdapter authorizedAdapter;
}

Future<_Harness> _createHarness({
  required Future<ResponseBody> Function(RequestOptions options) publicHandler,
  required Future<ResponseBody> Function(RequestOptions options)
  authorizedHandler,
  StoredTokens? tokens,
}) async {
  final storage = InMemoryTokenStorage();
  if (tokens != null) {
    await storage.write(tokens);
  }

  final publicAdapter = FakeHttpAdapter(publicHandler);
  final publicDio = createBaseDio(_config)..httpClientAdapter = publicAdapter;
  final coordinator = SessionCoordinator(
    storage: storage,
    publicClient: ApiClient(publicDio),
  );

  final authorizedAdapter = FakeHttpAdapter(authorizedHandler);
  final authorizedDio = createBaseDio(_config)
    ..httpClientAdapter = authorizedAdapter;
  authorizedDio.interceptors.add(
    AuthInterceptor(dio: authorizedDio, tokenProvider: coordinator),
  );

  return _Harness(
    storage: storage,
    coordinator: coordinator,
    authorizedDio: authorizedDio,
    publicAdapter: publicAdapter,
    authorizedAdapter: authorizedAdapter,
  );
}

StoredTokens _storedTokens({
  String accessToken = 'expired-access',
  String refreshToken = 'stored-refresh',
}) {
  final now = DateTime.now().toUtc();
  return StoredTokens(
    accessToken: accessToken,
    refreshToken: refreshToken,
    accessTokenExpiresAtUtc: now.subtract(const Duration(minutes: 1)),
    refreshTokenExpiresAtUtc: now.add(const Duration(days: 7)),
  );
}

Map<String, dynamic> _refreshPayload(String accessToken) {
  return authPayload(accessToken: accessToken, refreshToken: 'rotated-refresh');
}

void main() {
  test('attaches the access token to authorized requests', () async {
    final harness = await _createHarness(
      tokens: _storedTokens(accessToken: 'valid-access'),
      publicHandler: (options) async => fail('refresh should not be called'),
      authorizedHandler: (options) async => jsonResponse({'ok': true}),
    );

    await harness.authorizedDio.get<dynamic>('/api/auth/me');

    expect(
      harness.authorizedAdapter.requests.single.headers['Authorization'],
      'Bearer valid-access',
    );
  });

  test('concurrent 401 responses share one refresh and are retried', () async {
    final refreshCompleter = Completer<ResponseBody>();
    var protectedCalls = 0;

    final harness = await _createHarness(
      tokens: _storedTokens(),
      publicHandler: (options) {
        expect(options.path, '/api/auth/refresh');
        expect(options.data, {'refreshToken': 'stored-refresh'});
        return refreshCompleter.future;
      },
      authorizedHandler: (options) async {
        protectedCalls++;
        if (options.headers['Authorization'] == 'Bearer new-access') {
          return jsonResponse({'id': 'user-1'});
        }
        return problemResponse(
          status: 401,
          code: 'unauthorized',
          detail: 'Access token expired.',
        );
      },
    );

    final first = harness.authorizedDio.get<dynamic>('/api/auth/me');
    final second = harness.authorizedDio.get<dynamic>('/api/patient/me');

    // Both requests reach the interceptor and wait for the same refresh.
    final deadline = DateTime.now().add(const Duration(seconds: 2));
    while ((harness.publicAdapter.requests.isEmpty ||
            harness.authorizedAdapter.requests.length < 2) &&
        DateTime.now().isBefore(deadline)) {
      await Future<void>.delayed(const Duration(milliseconds: 5));
    }
    expect(harness.publicAdapter.requests, hasLength(1));
    expect(harness.authorizedAdapter.requests, hasLength(2));

    refreshCompleter.complete(jsonResponse(_refreshPayload('new-access')));
    final responses = await Future.wait([first, second]);

    expect(responses.map((response) => response.statusCode), [200, 200]);
    expect(harness.publicAdapter.requests, hasLength(1));
    expect(protectedCalls, 4);
    expect(
      harness.authorizedAdapter.requests
          .skip(2)
          .map((request) => request.headers['Authorization']),
      everyElement('Bearer new-access'),
    );
    expect((await harness.storage.read())!.accessToken, 'new-access');
    expect((await harness.storage.read())!.refreshToken, 'rotated-refresh');
  });

  test(
    'a failed refresh clears tokens, announces expiry and does not retry',
    () async {
      final harness = await _createHarness(
        tokens: _storedTokens(),
        publicHandler: (options) async => problemResponse(
          status: 401,
          code: 'invalid_refresh_token',
          detail: 'The refresh token is invalid or expired.',
        ),
        authorizedHandler: (options) async => problemResponse(
          status: 401,
          code: 'unauthorized',
          detail: 'Access token expired.',
        ),
      );

      final expiredEvents = <void>[];
      final subscription = harness.coordinator.expired.listen(
        expiredEvents.add,
      );

      await expectLater(
        harness.authorizedDio.get<dynamic>('/api/auth/me'),
        throwsA(isA<DioException>()),
      );
      await Future<void>.delayed(Duration.zero);

      expect(await harness.storage.read(), isNull);
      expect(expiredEvents, hasLength(1));
      // One original request plus the single refresh attempt; no token retry.
      expect(harness.authorizedAdapter.requests, hasLength(1));
      expect(harness.publicAdapter.requests, hasLength(1));

      await subscription.cancel();
      harness.coordinator.dispose();
    },
  );

  test('a retried request that still fails is not refreshed again', () async {
    final harness = await _createHarness(
      tokens: _storedTokens(),
      publicHandler: (options) async =>
          jsonResponse(_refreshPayload('new-access')),
      authorizedHandler: (options) async => problemResponse(
        status: 401,
        code: 'unauthorized',
        detail: 'Still not allowed.',
      ),
    );

    await expectLater(
      harness.authorizedDio.get<dynamic>('/api/auth/me'),
      throwsA(isA<DioException>()),
    );

    expect(harness.publicAdapter.requests, hasLength(1));
    expect(harness.authorizedAdapter.requests, hasLength(2));
  });

  test('forbidden errors and public endpoints never trigger refresh', () async {
    final harness = await _createHarness(
      tokens: _storedTokens(),
      publicHandler: (options) async => fail('refresh should not be called'),
      authorizedHandler: (options) async => problemResponse(
        status: 403,
        code: 'forbidden',
        detail: 'Not allowed.',
      ),
    );

    await expectLater(
      harness.authorizedDio.get<dynamic>('/api/admin/overview'),
      throwsA(isA<DioException>()),
    );

    expect(harness.publicAdapter.requests, isEmpty);
    expect(harness.authorizedAdapter.requests, hasLength(1));
  });
}
