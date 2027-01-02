import 'app_user.dart';

abstract interface class AuthRepository {
  Future<AppUser> login({required String email, required String password});

  Future<AppUser> register({
    required String firstName,
    required String lastName,
    required String email,
    required String password,
    required bool privacyConsent,
  });

  Future<void> logout();

  /// Restores the persisted session. Returns null when there is no valid
  /// session. Throws on network or server failures so the UI can offer retry.
  Future<AppUser?> restoreSession();

  Future<void> forgotPassword({required String email});

  Future<void> resetPassword({
    required String email,
    required String token,
    required String newPassword,
  });
}
