import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../../../core/errors/api_exception.dart';
import '../data/authentication_providers.dart';
import '../domain/auth_repository.dart';
import 'auth_state.dart';

final authControllerProvider = AsyncNotifierProvider<AuthController, AuthState>(
  AuthController.new,
);

class AuthController extends AsyncNotifier<AuthState> {
  AuthRepository get _repository => ref.read(authRepositoryProvider);

  @override
  Future<AuthState> build() async {
    final expired = ref.watch(sessionExpiredStreamProvider);
    final subscription = expired.listen((_) {
      if (ref.mounted) {
        state = const AsyncData(AuthState.unauthenticated());
      }
    });
    ref.onDispose(subscription.cancel);

    return _restoreSession();
  }

  Future<AuthState> _restoreSession() async {
    try {
      final user = await _repository.restoreSession();
      return user == null
          ? const AuthState.unauthenticated()
          : AuthState.authenticated(user);
    } on ApiException catch (error) {
      return AuthState.failure(error.message);
    } catch (_) {
      return const AuthState.failure('Something went wrong. Try again.');
    }
  }

  Future<void> retryBootstrap() async {
    state = const AsyncLoading();
    state = AsyncData(await _restoreSession());
  }

  Future<void> login({required String email, required String password}) async {
    final user = await _repository.login(email: email, password: password);
    state = AsyncData(AuthState.authenticated(user));
  }

  Future<void> register({
    required String firstName,
    required String lastName,
    required String email,
    required String password,
    required bool privacyConsent,
  }) async {
    final user = await _repository.register(
      firstName: firstName,
      lastName: lastName,
      email: email,
      password: password,
      privacyConsent: privacyConsent,
    );
    state = AsyncData(AuthState.authenticated(user));
  }

  Future<void> logout() async {
    try {
      await _repository.logout();
    } finally {
      state = const AsyncData(AuthState.unauthenticated());
    }
  }

  Future<void> forgotPassword({required String email}) {
    return _repository.forgotPassword(email: email);
  }

  Future<void> resetPassword({
    required String email,
    required String token,
    required String newPassword,
  }) async {
    await _repository.resetPassword(
      email: email,
      token: token,
      newPassword: newPassword,
    );
    state = const AsyncData(AuthState.unauthenticated());
  }
}
