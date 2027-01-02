import 'package:appointmed_flutter/app/config/app_config.dart';
import 'package:appointmed_flutter/core/errors/api_exception.dart';
import 'package:appointmed_flutter/core/network/api_client.dart';
import 'package:appointmed_flutter/core/network/auth_interceptor.dart';
import 'package:appointmed_flutter/core/network/dio_factory.dart';
import 'package:appointmed_flutter/core/storage/token_storage.dart';
import 'package:appointmed_flutter/features/authentication/data/auth_api.dart';
import 'package:appointmed_flutter/features/authentication/data/auth_repository_impl.dart';
import 'package:appointmed_flutter/features/authentication/data/session_coordinator.dart';
import 'package:appointmed_flutter/features/authentication/domain/app_role.dart';
import 'package:dio/dio.dart';
import 'package:flutter_test/flutter_test.dart';

import '../../support/fake_auth_repository.dart';
import '../../support/fake_http_adapter.dart';

final _config = AppConfig(
  environment: AppEnvironment.staging,
  apiBaseUrl: Uri(scheme: 'https', host: 'api.example.com'),
);

class _RepositoryHarness {
  _RepositoryHarness({
    required this.repository,
    required this.storage,
    required this.publicAdapter,
    required this.authorizedAdapter,
    required this.coordinator,
    required this.refreshCalls,
  });

  final AuthRepositoryImpl repository;
  final InMemoryTokenStorage storage;
  final FakeHttpAdapter publicAdapter;
  final FakeHttpAdapter authorizedAdapter;
  final SessionCoordinator coordinator;
  final List<RequestOptions> refreshCalls;
}

Future<_RepositoryHarness> _createRepository({
  required Future<ResponseBody> Function(RequestOptions options) publicHandler,
  required Future<ResponseBody> Function(RequestOptions options)
  authorizedHandler,
  StoredTokens? tokens,
}) async {
  final storage = InMemoryTokenStorage();
  if (tokens != null) {
    await storage.write(tokens);
  }
  final refreshCalls = <RequestOptions>[];

  final publicAdapter = FakeHttpAdapter((options) {
    if (options.path == '/api/auth/refresh') {
      refreshCalls.add(options);
    }
    return publicHandler(options);
  });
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

  final api = AuthApi(
    publicClient: ApiClient(publicDio),
    authorizedClient: ApiClient(authorizedDio),
  );

  return _RepositoryHarness(
    repository: AuthRepositoryImpl(api: api, session: coordinator),
    storage: storage,
    publicAdapter: publicAdapter,
    authorizedAdapter: authorizedAdapter,
    coordinator: coordinator,
    refreshCalls: refreshCalls,
  );
}

StoredTokens _tokens() {
  final now = DateTime.now().toUtc();
  return StoredTokens(
    accessToken: 'old-access',
    refreshToken: 'old-refresh',
    accessTokenExpiresAtUtc: now.add(const Duration(minutes: 15)),
    refreshTokenExpiresAtUtc: now.add(const Duration(days: 7)),
  );
}

void main() {
  test(
    'login trims email, posts credentials, stores tokens and maps roles',
    () async {
      late Map<String, dynamic> sentBody;
      final harness = await _createRepository(
        tokens: _tokens(),
        publicHandler: (options) async {
          expect(options.path, '/api/auth/login');
          sentBody = Map<String, dynamic>.from(options.data as Map);
          return jsonResponse(
            authPayload(
              accessToken: 'access-1',
              refreshToken: 'refresh-1',
              email: 'doctor@example.com',
              firstName: 'Dana',
              lastName: 'Doctor',
              roles: ['Doctor', 'Patient'],
            ),
          );
        },
        authorizedHandler: (options) async =>
            fail('unexpected authorized call'),
      );

      final user = await harness.repository.login(
        email: '  doctor@example.com ',
        password: 'Password123!',
      );

      expect(sentBody, {
        'email': 'doctor@example.com',
        'password': 'Password123!',
      });
      expect(user.email, 'doctor@example.com');
      expect(user.displayName, 'Dana Doctor');
      expect(user.initials, 'DD');
      expect(user.roles, {AppRole.doctor, AppRole.patient});
      expect(user.primaryRole, AppRole.doctor);
      final stored = await harness.storage.read();
      expect(stored?.accessToken, 'access-1');
      expect(stored?.refreshToken, 'refresh-1');
    },
  );

  test(
    'login failure maps the ProblemDetails error and keeps storage empty',
    () async {
      final harness = await _createRepository(
        publicHandler: (options) async => problemResponse(
          status: 401,
          code: 'invalid_credentials',
          detail: 'The email or password is incorrect.',
        ),
        authorizedHandler: (options) async =>
            fail('unexpected authorized call'),
      );

      await expectLater(
        harness.repository.login(
          email: 'patient@example.com',
          password: 'wrong-password',
        ),
        throwsA(
          isA<ApiException>()
              .having((error) => error.code, 'code', 'invalid_credentials')
              .having(
                (error) => error.message,
                'message',
                'The email or password is incorrect.',
              ),
        ),
      );
      expect(await harness.storage.read(), isNull);
    },
  );

  test('login account locked error maps with the stable code', () async {
    final harness = await _createRepository(
      publicHandler: (options) async => problemResponse(
        status: 423,
        code: 'account_locked',
        detail: 'This account is temporarily locked.',
      ),
      authorizedHandler: (options) async => fail('unexpected authorized call'),
    );

    await expectLater(
      harness.repository.login(
        email: 'patient@example.com',
        password: 'Password123!',
      ),
      throwsA(
        isA<ApiException>().having(
          (error) => error.code,
          'code',
          'account_locked',
        ),
      ),
    );
  });

  test(
    'register posts trimmed fields, consent and saves the session',
    () async {
      late Map<String, dynamic> sentBody;
      final harness = await _createRepository(
        publicHandler: (options) async {
          expect(options.path, '/api/auth/register');
          sentBody = Map<String, dynamic>.from(options.data as Map);
          return jsonResponse(
            authPayload(
              roles: ['Patient'],
              email: 'new@example.com',
              firstName: 'Nina',
              lastName: 'New',
            ),
            statusCode: 201,
          );
        },
        authorizedHandler: (options) async =>
            fail('unexpected authorized call'),
      );

      final user = await harness.repository.register(
        firstName: ' Nina ',
        lastName: ' New ',
        email: ' new@example.com ',
        password: 'Password123!',
        privacyConsent: true,
      );

      expect(sentBody, {
        'email': 'new@example.com',
        'password': 'Password123!',
        'firstName': 'Nina',
        'lastName': 'New',
        'privacyConsent': true,
      });
      expect(user.primaryRole, AppRole.patient);
      expect((await harness.storage.read())?.accessToken, 'access-token');
    },
  );

  test('register surfaces validation field errors', () async {
    final harness = await _createRepository(
      publicHandler: (options) async => problemResponse(
        status: 400,
        code: 'validation_failed',
        detail: 'One or more validation errors occurred.',
        errors: {
          'Email': ['That email is already registered.'],
          'Password': ['Password must be at least 12 characters.'],
        },
      ),
      authorizedHandler: (options) async => fail('unexpected authorized call'),
    );

    await expectLater(
      harness.repository.register(
        firstName: 'Nina',
        lastName: 'New',
        email: 'new@example.com',
        password: 'short',
        privacyConsent: true,
      ),
      throwsA(
        isA<ApiException>()
            .having(
              (error) => error.fieldError('email'),
              'email error',
              'That email is already registered.',
            )
            .having(
              (error) => error.fieldError('password'),
              'password error',
              'Password must be at least 12 characters.',
            ),
      ),
    );
  });

  test('register email conflict maps the stable code', () async {
    final harness = await _createRepository(
      publicHandler: (options) async => problemResponse(
        status: 409,
        code: 'email_already_registered',
        detail: 'An account with this email already exists.',
      ),
      authorizedHandler: (options) async => fail('unexpected authorized call'),
    );

    await expectLater(
      harness.repository.register(
        firstName: 'Nina',
        lastName: 'New',
        email: 'new@example.com',
        password: 'Password123!',
        privacyConsent: true,
      ),
      throwsA(
        isA<ApiException>().having(
          (error) => error.code,
          'code',
          'email_already_registered',
        ),
      ),
    );
  });

  test(
    'logout calls the API with the refresh token and clears tokens',
    () async {
      final harness = await _createRepository(
        tokens: _tokens(),
        publicHandler: (options) async => fail('unexpected public call'),
        authorizedHandler: (options) async {
          expect(options.path, '/api/auth/logout');
          expect(options.data, {'refreshToken': 'old-refresh'});
          expect(options.headers['Authorization'], 'Bearer old-access');
          return jsonResponse(null, statusCode: 204);
        },
      );

      await harness.repository.logout();

      expect(await harness.storage.read(), isNull);
    },
  );

  test(
    'logout clears local tokens even when the server is unreachable',
    () async {
      final harness = await _createRepository(
        tokens: _tokens(),
        publicHandler: (options) async => fail('unexpected public call'),
        authorizedHandler: (options) async => throw DioException(
          requestOptions: options,
          type: DioExceptionType.connectionError,
        ),
      );

      await harness.repository.logout();

      expect(await harness.storage.read(), isNull);
    },
  );

  test('restoreSession returns null without stored tokens', () async {
    final harness = await _createRepository(
      publicHandler: (options) async => fail('unexpected public call'),
      authorizedHandler: (options) async => fail('unexpected authorized call'),
    );

    expect(await harness.repository.restoreSession(), isNull);
    expect(harness.authorizedAdapter.requests, isEmpty);
  });

  test('restoreSession loads the current user and roles from /me', () async {
    final harness = await _createRepository(
      tokens: _tokens(),
      publicHandler: (options) async => fail('unexpected public call'),
      authorizedHandler: (options) async {
        expect(options.path, '/api/auth/me');
        expect(options.headers['Authorization'], 'Bearer old-access');
        return jsonResponse(
          currentUserPayload(
            roles: ['Administrator', 'Doctor'],
            permissions: ['users.read'],
          ),
        );
      },
    );

    final user = await harness.repository.restoreSession();

    expect(user, isNotNull);
    expect(user!.roles, {AppRole.administrator, AppRole.doctor});
    expect(user.primaryRole, AppRole.administrator);
    expect(user.permissions, {'users.read'});
    expect((await harness.storage.read())?.accessToken, 'old-access');
  });

  test('restoreSession clears tokens when /me is unauthorized', () async {
    final harness = await _createRepository(
      tokens: _tokens(),
      publicHandler: (options) async => problemResponse(
        status: 401,
        code: 'invalid_refresh_token',
        detail: 'Refresh token expired.',
      ),
      authorizedHandler: (options) async => problemResponse(
        status: 401,
        code: 'unauthorized',
        detail: 'Access token expired.',
      ),
    );

    final user = await harness.repository.restoreSession();

    expect(user, isNull);
    expect(await harness.storage.read(), isNull);
    expect(harness.refreshCalls, hasLength(1));
  });

  test(
    'restoreSession rethrows network failures for the retry screen',
    () async {
      final harness = await _createRepository(
        tokens: _tokens(),
        publicHandler: (options) async => fail('unexpected public call'),
        authorizedHandler: (options) async => throw DioException(
          requestOptions: options,
          type: DioExceptionType.connectionError,
        ),
      );

      await expectLater(
        harness.repository.restoreSession(),
        throwsA(
          isA<ApiException>().having(
            (error) => error.kind,
            'kind',
            ApiErrorKind.network,
          ),
        ),
      );
      expect(await harness.storage.read(), isNotNull);
    },
  );

  test('forgotPassword trims the email and treats 204 as success', () async {
    late Map<String, dynamic> sentBody;
    final harness = await _createRepository(
      publicHandler: (options) async {
        expect(options.path, '/api/auth/forgot-password');
        sentBody = Map<String, dynamic>.from(options.data as Map);
        return jsonResponse(null, statusCode: 204);
      },
      authorizedHandler: (options) async => fail('unexpected authorized call'),
    );

    await harness.repository.forgotPassword(email: ' patient@example.com ');

    expect(sentBody, {'email': 'patient@example.com'});
  });

  test(
    'resetPassword posts the token and new password and clears tokens',
    () async {
      late Map<String, dynamic> sentBody;
      final harness = await _createRepository(
        tokens: _tokens(),
        publicHandler: (options) async {
          expect(options.path, '/api/auth/reset-password');
          sentBody = Map<String, dynamic>.from(options.data as Map);
          return jsonResponse(null, statusCode: 204);
        },
        authorizedHandler: (options) async =>
            fail('unexpected authorized call'),
      );

      await harness.repository.resetPassword(
        email: ' patient@example.com ',
        token: 'reset-token',
        newPassword: 'NewPassword123!',
      );

      expect(sentBody, {
        'email': 'patient@example.com',
        'token': 'reset-token',
        'newPassword': 'NewPassword123!',
      });
      expect(await harness.storage.read(), isNull);
    },
  );

  test('resetPassword maps an invalid reset token', () async {
    final harness = await _createRepository(
      publicHandler: (options) async => problemResponse(
        status: 400,
        code: 'invalid_reset_token',
        detail: 'This reset link is invalid or has expired.',
      ),
      authorizedHandler: (options) async => fail('unexpected authorized call'),
    );

    await expectLater(
      harness.repository.resetPassword(
        email: 'patient@example.com',
        token: 'bad-token',
        newPassword: 'NewPassword123!',
      ),
      throwsA(
        isA<ApiException>().having(
          (error) => error.code,
          'code',
          'invalid_reset_token',
        ),
      ),
    );
  });

  test('AppUser prefers administrator over doctor over patient', () {
    expect(testUser(roles: {AppRole.patient}).primaryRole, AppRole.patient);
    expect(
      testUser(roles: {AppRole.patient, AppRole.doctor}).primaryRole,
      AppRole.doctor,
    );
    expect(
      testUser(roles: {AppRole.patient, AppRole.doctor, AppRole.administrator})
          .primaryRole,
      AppRole.administrator,
    );
    expect(testUser(roles: {}).primaryRole, isNull);
  });
}
