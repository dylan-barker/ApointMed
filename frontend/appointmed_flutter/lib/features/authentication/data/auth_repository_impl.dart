import '../../../core/errors/api_exception.dart';
import '../domain/app_user.dart';
import '../domain/auth_repository.dart';
import 'auth_api.dart';
import 'auth_mapper.dart';
import 'models/auth_requests.dart';
import 'session_coordinator.dart';

class AuthRepositoryImpl implements AuthRepository {
  AuthRepositoryImpl({required this.api, required this.session});

  final AuthApi api;
  final SessionCoordinator session;

  @override
  Future<AppUser> login({
    required String email,
    required String password,
  }) async {
    final response = await api.login(
      LoginRequest(email: email.trim(), password: password),
    );
    await session.saveTokens(response, resetCsrf: true);
    return AuthMapper.fromAuthUser(response.user);
  }

  @override
  Future<AppUser> register({
    required String firstName,
    required String lastName,
    required String email,
    required String password,
    required bool privacyConsent,
  }) async {
    final response = await api.register(
      RegisterRequest(
        email: email.trim(),
        password: password,
        firstName: firstName.trim(),
        lastName: lastName.trim(),
        privacyConsent: privacyConsent,
      ),
    );
    await session.saveTokens(response, resetCsrf: true);
    return AuthMapper.fromAuthUser(response.user);
  }

  @override
  Future<void> logout() async {
    final tokens = await session.readTokens();
    if (tokens != null || session.useWebCookies) {
      try {
        final csrfToken = await session.getCsrfToken();
        await api.logout(tokens?.refreshToken ?? '', csrfToken: csrfToken);
      } on ApiException {
        // The local session is cleared even when the server cannot be reached.
      }
    }
    await session.clearTokens();
  }

  @override
  Future<AppUser?> restoreSession() async {
    final tokens = await session.readTokens();
    if (tokens == null && !session.useWebCookies) {
      return null;
    }

    try {
      final current = await api.getCurrentUser();
      return AuthMapper.fromCurrentUser(current);
    } on ApiException catch (error) {
      if (error.isAuthenticationFailure) {
        await session.clearTokens();
        return null;
      }
      rethrow;
    }
  }

  @override
  Future<void> forgotPassword({required String email}) {
    return api.forgotPassword(ForgotPasswordRequest(email: email.trim()));
  }

  @override
  Future<void> resetPassword({
    required String email,
    required String token,
    required String newPassword,
  }) async {
    await api.resetPassword(
      ResetPasswordRequest(
        email: email.trim(),
        token: token,
        newPassword: newPassword,
      ),
    );
    await session.clearTokens();
  }
}
