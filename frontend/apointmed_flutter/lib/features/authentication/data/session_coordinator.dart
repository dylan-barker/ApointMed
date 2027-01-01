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
  SessionCoordinator({required this.storage, required this.publicClient});

  final TokenStorage storage;
  final ApiClient publicClient;
  final StreamController<void> _expiredController =
      StreamController<void>.broadcast();

  Future<String?>? _refreshInFlight;

  Stream<void> get expired => _expiredController.stream;

  Future<StoredTokens?> readTokens() => storage.read();

  Future<void> saveTokens(AuthResponse response) {
    return storage.write(
      StoredTokens(
        accessToken: response.accessToken,
        refreshToken: response.refreshToken,
        accessTokenExpiresAtUtc: response.accessTokenExpiresAtUtc.toUtc(),
        refreshTokenExpiresAtUtc: response.refreshTokenExpiresAtUtc.toUtc(),
      ),
    );
  }

  Future<void> clearTokens() => storage.clear();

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
    if (tokens == null) {
      return null;
    }

    try {
      final response = await publicClient.post<AuthResponse>(
        '/api/auth/refresh',
        data: RefreshTokenRequest(refreshToken: tokens.refreshToken).toJson(),
        decoder: (data) =>
            AuthResponse.fromJson(Map<String, dynamic>.from(data as Map)),
      );
      await saveTokens(response);
      return response.accessToken;
    } on ApiException catch (error) {
      if (error.isAuthenticationFailure) {
        await storage.clear();
        _notifyExpired();
        return null;
      }
      rethrow;
    }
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
