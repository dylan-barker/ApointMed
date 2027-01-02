import 'package:appointmed_flutter/features/authentication/domain/app_role.dart';
import 'package:appointmed_flutter/features/authentication/domain/app_user.dart';
import 'package:appointmed_flutter/features/authentication/domain/auth_repository.dart';

AppUser testUser({
  String id = 'user-1',
  String email = 'user@example.com',
  String firstName = 'Test',
  String lastName = 'User',
  Set<AppRole> roles = const {AppRole.patient},
  Set<String> permissions = const {},
}) {
  return AppUser(
    id: id,
    email: email,
    firstName: firstName,
    lastName: lastName,
    roles: roles,
    permissions: permissions,
  );
}

/// Scriptable stand-in for the real auth repository.
class FakeAuthRepository implements AuthRepository {
  FakeAuthRepository({
    this.restoredUser,
    this.restoreError,
    this.loginUser,
    this.loginError,
    this.registerUser,
    this.registerError,
    this.logoutError,
    this.forgotError,
    this.resetError,
  });

  AppUser? restoredUser;
  Object? restoreError;
  AppUser? loginUser;
  Object? loginError;
  AppUser? registerUser;
  Object? registerError;
  Object? logoutError;
  Object? forgotError;
  Object? resetError;

  int restoreCalls = 0;
  int logoutCalls = 0;
  String? lastLoginEmail;
  String? lastLoginPassword;
  String? lastRegisterEmail;
  bool? lastPrivacyConsent;
  String? lastForgotEmail;
  String? lastResetEmail;
  String? lastResetToken;
  String? lastResetPassword;

  @override
  Future<AppUser?> restoreSession() async {
    restoreCalls++;
    if (restoreError case final error?) {
      throw error;
    }
    return restoredUser;
  }

  @override
  Future<AppUser> login({
    required String email,
    required String password,
  }) async {
    lastLoginEmail = email;
    lastLoginPassword = password;
    if (loginError case final error?) {
      throw error;
    }
    return loginUser ?? testUser();
  }

  @override
  Future<AppUser> register({
    required String firstName,
    required String lastName,
    required String email,
    required String password,
    required bool privacyConsent,
  }) async {
    lastRegisterEmail = email;
    lastPrivacyConsent = privacyConsent;
    if (registerError case final error?) {
      throw error;
    }
    return registerUser ??
        testUser(firstName: firstName, lastName: lastName, email: email);
  }

  @override
  Future<void> logout() async {
    logoutCalls++;
    if (logoutError case final error?) {
      throw error;
    }
  }

  @override
  Future<void> forgotPassword({required String email}) async {
    lastForgotEmail = email;
    if (forgotError case final error?) {
      throw error;
    }
  }

  @override
  Future<void> resetPassword({
    required String email,
    required String token,
    required String newPassword,
  }) async {
    lastResetEmail = email;
    lastResetToken = token;
    lastResetPassword = newPassword;
    if (resetError case final error?) {
      throw error;
    }
  }
}
