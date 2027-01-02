import 'dart:async';

import '../../../core/network/api_client.dart';
import '../../../core/network/auth_interceptor.dart';
import '../../../core/errors/api_exception.dart';
import '../../../core/storage/token_storage.dart';
import 'models/auth_requests.dart';
import 'models/auth_response.dart';

/// Owns persisted tokens, performs the single shared refresh and announces
/// when the session has expired.
class SessionCoordinator implements AuthTokenProvider {
  SessionCoordinator({
    required this.storage,
    required this.publicClient,
    this.useWebCookies = false,
  });

  final TokenStorage storage;
  final ApiClient publicClient;
  final bool useWebCookies;
  final StreamController<void> _expiredController =
      StreamController<void>.broadcast();

  Future<String?>? _refreshInFlight;
  String? _csrfToken;

  Stream<void> get expired => _expiredController.stream;

  Future<StoredTokens?> readTokens() => storage.read();

  Future<void> saveTokens(
    AuthResponse response, {
    bool resetCsrf = false,
  }) async {
    if (!useWebCookies &&
        (response.refreshToken == null ||
            response.refreshTokenExpiresAtUtc == null)) {
      throw const ApiException(
        kind: ApiErrorKind.unknown,
        code: 'invalid_response',
        message: 'The server returned an unexpected response.',
      );
    }

    if (resetCsrf) {
      _csrfToken = null;
    }

    return storage.write(
      StoredTokens(
        accessToken: response.accessToken,
        refreshToken: response.refreshToken ?? '',
        accessTokenExpiresAtUtc: response.accessTokenExpiresAtUtc.toUtc(),
        refreshTokenExpiresAtUtc:
            (response.refreshTokenExpiresAtUtc ??
                    response.accessTokenExpiresAtUtc)
                .toUtc(),
      ),
    );
  }

  Future<void> clearTokens() {
    _csrfToken = null;
    return storage.clear();
  }

  Future<String?> getCsrfToken() {
    if (!useWebCookies) {
      return Future.value(null);
    }
    return _getWebCsrfToken();
  }

  @override
  Future<String?> getAccessToken() async {
    final tokens = await storage.read();
    return tokens?.accessToken;
  }

  @override
  Future<String?> refreshAccessToken() {
    final existing = _refreshInFlight;
    if (existing != null) {
      return existing;
    }

    late final Future<String?> future;
    future = _performRefresh().whenComplete(() {
      if (identical(_refreshInFlight, future)) {
        _refreshInFlight = null;
      }
    });
    _refreshInFlight = future;
    return future;
  }

  Future<String?> _performRefresh() async {
    final tokens = await storage.read();
    if (!useWebCookies && tokens == null) {
      return null;
    }

    try {
      if (useWebCookies) {
        final response = await _webRefresh();
        await saveTokens(response);
        return response.accessToken;
      }

      final response = await publicClient.post<AuthResponse>(
        '/api/auth/refresh',
        data: RefreshTokenRequest(refreshToken: tokens!.refreshToken).toJson(),
        decoder: (data) =>
            AuthResponse.fromJson(Map<String, dynamic>.from(data as Map)),
      );
      await saveTokens(response);
      return response.accessToken;
    } on ApiException catch (error) {
      if (error.isAuthenticationFailure) {
        await clearTokens();
        _notifyExpired();
        return null;
      }
      rethrow;
    }
  }

  Future<AuthResponse> _webRefresh() async {
    var csrfToken = await _getWebCsrfToken();
    try {
      return await _postWebRefresh(csrfToken);
    } on ApiException catch (error) {
      if (error.isForbidden && error.code == 'csrf_validation_failed') {
        _csrfToken = null;
        csrfToken = await _getWebCsrfToken();
        return _postWebRefresh(csrfToken);
      }
      rethrow;
    }
  }

  Future<AuthResponse> _postWebRefresh(String csrfToken) {
    return publicClient.post<AuthResponse>(
      '/api/auth/web/refresh',
      headers: {'X-CSRF-Token': csrfToken},
      decoder: (data) =>
          AuthResponse.fromJson(Map<String, dynamic>.from(data as Map)),
    );
  }

  Future<String> _getWebCsrfToken() async {
    final existing = _csrfToken;
    if (existing != null && existing.isNotEmpty) {
      return existing;
    }

    final data = await publicClient.get<Map<String, dynamic>>(
      '/api/auth/web/csrf',
      decoder: (value) => Map<String, dynamic>.from(value as Map),
    );
    final token = data['csrfToken'];
    if (token is! String || token.isEmpty) {
      throw const ApiException(
        kind: ApiErrorKind.unknown,
        code: 'invalid_response',
        message: 'The server returned an unexpected response.',
      );
    }
    _csrfToken = token;
    return token;
  }

  void _notifyExpired() {
    if (!_expiredController.isClosed) {
      _expiredController.add(null);
    }
  }

  void dispose() {
    _expiredController.close();
  }
}
