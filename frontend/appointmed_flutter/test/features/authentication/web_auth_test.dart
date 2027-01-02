import 'package:appointmed_flutter/app/config/app_config.dart';
import 'package:appointmed_flutter/core/network/api_client.dart';
import 'package:appointmed_flutter/core/network/auth_interceptor.dart';
import 'package:appointmed_flutter/core/network/dio_factory.dart';
import 'package:appointmed_flutter/core/storage/secure_token_storage.dart';
import 'package:appointmed_flutter/core/storage/token_storage.dart';
import 'package:appointmed_flutter/features/authentication/data/auth_api.dart';
import 'package:appointmed_flutter/features/authentication/data/auth_repository_impl.dart';
import 'package:appointmed_flutter/features/authentication/data/authentication_providers.dart';
import 'package:appointmed_flutter/features/authentication/data/session_coordinator.dart';
import 'package:dio/dio.dart';
import 'package:flutter_test/flutter_test.dart';

import '../../support/fake_http_adapter.dart';

final _config = AppConfig(
  environment: AppEnvironment.staging,
  apiBaseUrl: Uri(scheme: 'https', host: 'api.example.com'),
);

class _WebHarness {
  _WebHarness({
    required this.repository,
    required this.storage,
    required this.coordinator,
    required this.publicAdapter,
    required this.authorizedAdapter,
  });

  final AuthRepositoryImpl repository;
  final InMemoryTokenStorage storage;
  final SessionCoordinator coordinator;
  final FakeHttpAdapter publicAdapter;
  final FakeHttpAdapter authorizedAdapter;
}

Future<_WebHarness> _createWebHarness({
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
    useWebCookies: true,
  );
  final authorizedAdapter = FakeHttpAdapter(authorizedHandler);
  final authorizedDio = createBaseDio(_config)
    ..httpClientAdapter = authorizedAdapter;
  authorizedDio.interceptors.add(
    AuthInterceptor(dio: authorizedDio, tokenProvider: coordinator),
  );
  final api = AuthApi(
    publicClient: ApiClient(publicDio),
    authorizedClient: ApiClient(authorizedDio),
    useWebAuth: true,
  );

  return _WebHarness(
    repository: AuthRepositoryImpl(api: api, session: coordinator),
    storage: storage,
    coordinator: coordinator,
    publicAdapter: publicAdapter,
    authorizedAdapter: authorizedAdapter,
  );
}

Map<String, dynamic> _webAuthPayload({String accessToken = 'access-token'}) {
  final now = DateTime.now().toUtc();
  return {
    'accessToken': accessToken,
    'tokenType': 'Bearer',
    'accessTokenExpiresAtUtc': now
        .add(const Duration(minutes: 15))
        .toIso8601String(),
    'expiresIn': 900,
    'refreshToken': null,
    'refreshTokenExpiresAtUtc': null,
    'user': {
      'id': 'user-1',
      'email': 'web@example.com',
      'firstName': 'Web',
      'lastName': 'User',
      'roles': ['Patient'],
    },
  };
}

StoredTokens _webMemoryTokens() {
  final now = DateTime.now().toUtc();
  return StoredTokens(
    accessToken: 'web-access',
    refreshToken: '',
    accessTokenExpiresAtUtc: now.add(const Duration(minutes: 15)),
    refreshTokenExpiresAtUtc: now,
  );
}

void main() {
  test(
    'web selects in-memory token storage and mobile keeps secure storage',
    () {
      expect(createTokenStorage(isWeb: true), isA<InMemoryTokenStorage>());
      expect(createTokenStorage(isWeb: false), isA<SecureTokenStorage>());
    },
  );

  test(
    'web login uses the web endpoint and keeps only the access token',
    () async {
      late Map<String, dynamic> sentBody;
      final harness = await _createWebHarness(
        publicHandler: (options) async {
          expect(options.path, '/api/auth/web/login');
          sentBody = Map<String, dynamic>.from(options.data as Map);
          return jsonResponse(_webAuthPayload(accessToken: 'web-access'));
        },
        authorizedHandler: (options) async =>
            fail('unexpected authorized call'),
      );

      final user = await harness.repository.login(
        email: '  web@example.com ',
        password: 'Password123!',
      );

      expect(sentBody, {
        'email': 'web@example.com',
        'password': 'Password123!',
      });
      expect(user.email, 'web@example.com');
      final stored = await harness.storage.read();
      expect(stored?.accessToken, 'web-access');
      expect(stored?.refreshToken, isEmpty);
    },
  );

  test(
    'web restore refreshes with cookie and CSRF header when memory is empty',
    () async {
      var meCalls = 0;
      final harness = await _createWebHarness(
        publicHandler: (options) async {
          if (options.path == '/api/auth/web/csrf') {
            return jsonResponse({'csrfToken': 'csrf-1'});
          }
          if (options.path == '/api/auth/web/refresh') {
            expect(options.headers['X-CSRF-Token'], 'csrf-1');
            expect(options.data, isNull);
            return jsonResponse(_webAuthPayload(accessToken: 'fresh-access'));
          }
          fail('unexpected public request: ${options.path}');
        },
        authorizedHandler: (options) async {
          expect(options.path, '/api/auth/me');
          meCalls++;
          if (meCalls == 1) {
            expect(options.headers['Authorization'], isNull);
            return problemResponse(
              status: 401,
              code: 'unauthorized',
              detail: 'Access token expired.',
            );
          }
          expect(options.headers['Authorization'], 'Bearer fresh-access');
          return jsonResponse(currentUserPayload(email: 'web@example.com'));
        },
      );

      final user = await harness.repository.restoreSession();

      expect(user, isNotNull);
      expect(user!.email, 'web@example.com');
      expect(harness.publicAdapter.requests.map((request) => request.path), [
        '/api/auth/web/csrf',
        '/api/auth/web/refresh',
      ]);
      expect(meCalls, 2);
      expect((await harness.storage.read())?.accessToken, 'fresh-access');
    },
  );

  test('web refresh retries once after a stale CSRF token', () async {
    var csrfCalls = 0;
    var refreshCalls = 0;
    final harness = await _createWebHarness(
      publicHandler: (options) async {
        if (options.path == '/api/auth/web/csrf') {
          csrfCalls++;
          return jsonResponse({
            'csrfToken': csrfCalls == 1 ? 'stale' : 'fresh',
          });
        }
        if (options.path == '/api/auth/web/refresh') {
          refreshCalls++;
          expect(
            options.headers['X-CSRF-Token'],
            refreshCalls == 1 ? 'stale' : 'fresh',
          );
          if (refreshCalls == 1) {
            return problemResponse(
              status: 403,
              code: 'csrf_validation_failed',
              detail: 'The CSRF token is missing or invalid.',
            );
          }
          return jsonResponse(_webAuthPayload(accessToken: 'fresh-access'));
        }
        fail('unexpected public request: ${options.path}');
      },
      authorizedHandler: (options) async {
        if (options.headers['Authorization'] == 'Bearer fresh-access') {
          return jsonResponse(currentUserPayload(email: 'web@example.com'));
        }
        return problemResponse(
          status: 401,
          code: 'unauthorized',
          detail: 'Access token expired.',
        );
      },
    );

    final user = await harness.repository.restoreSession();

    expect(user, isNotNull);
    expect(csrfCalls, 2);
    expect(refreshCalls, 2);
  });

  test('web logout sends CSRF header and clears memory tokens', () async {
    final harness = await _createWebHarness(
      tokens: _webMemoryTokens(),
      publicHandler: (options) async {
        if (options.path == '/api/auth/web/csrf') {
          return jsonResponse({'csrfToken': 'csrf-logout'});
        }
        fail('unexpected public request: ${options.path}');
      },
      authorizedHandler: (options) async {
        expect(options.path, '/api/auth/web/logout');
        expect(options.headers['Authorization'], 'Bearer web-access');
        expect(options.headers['X-CSRF-Token'], 'csrf-logout');
        expect(options.data, isNull);
        return jsonResponse(null, statusCode: 204);
      },
    );

    await harness.repository.logout();

    expect(await harness.storage.read(), isNull);
  });

  test(
    'web restore clears the session when cookie refresh is rejected',
    () async {
      final harness = await _createWebHarness(
        publicHandler: (options) async {
          if (options.path == '/api/auth/web/csrf') {
            return jsonResponse({'csrfToken': 'csrf-1'});
          }
          if (options.path == '/api/auth/web/refresh') {
            return problemResponse(
              status: 401,
              code: 'invalid_refresh_token',
              detail: 'The refresh token is invalid or has expired.',
            );
          }
          fail('unexpected public request: ${options.path}');
        },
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

      final user = await harness.repository.restoreSession();
      await Future<void>.delayed(Duration.zero);

      expect(user, isNull);
      expect(await harness.storage.read(), isNull);
      expect(expiredEvents, hasLength(1));
      expect(harness.authorizedAdapter.requests, hasLength(1));
      await subscription.cancel();
      harness.coordinator.dispose();
    },
  );
}
