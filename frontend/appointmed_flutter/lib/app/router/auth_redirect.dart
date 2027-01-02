import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../../features/authentication/domain/app_role.dart';
import '../../features/authentication/presentation/auth_state.dart';
import 'app_routes.dart';

/// Central route guard. Redirects based on session status and role.
String? resolveAuthRedirect({
  required AsyncValue<AuthState> auth,
  required Uri uri,
}) {
  final path = uri.path;

  if (!auth.hasValue) {
    // Keep a password-reset link that opened the app while the session is
    // still being restored; the screen does not need an account.
    return path == AppRoutes.splash ||
            path == AppRoutes.resetPassword ||
            path == AppRoutes.privacyNotice
        ? null
        : AppRoutes.splash;
  }

  final state = auth.requireValue;

  if (state.hasFailure) {
    return path == AppRoutes.splash ||
            path == AppRoutes.resetPassword ||
            path == AppRoutes.privacyNotice
        ? null
        : AppRoutes.splash;
  }

  if (state.isUnauthenticated) {
    if (path == AppRoutes.login ||
        path == AppRoutes.register ||
        path == AppRoutes.forgotPassword ||
        path == AppRoutes.resetPassword ||
        path == AppRoutes.privacyNotice) {
      return null;
    }
    return AppRoutes.login;
  }

  final user = state.user;
  if (user == null) {
    return AppRoutes.login;
  }

  final role = user.primaryRole ?? AppRole.patient;
  final home = AppRoutes.homeForRole(role);

  if (path == AppRoutes.resetPassword) {
    return null;
  }

  if (path == AppRoutes.privacy || path == AppRoutes.privacyNotice) {
    return null;
  }

  if (path == '/' || path == AppRoutes.splash) {
    return home;
  }

  if (path == AppRoutes.login ||
      path == AppRoutes.register ||
      path == AppRoutes.forgotPassword) {
    return home;
  }

  final isInRoleSection = path == home || path.startsWith('$home/');
  if (!isInRoleSection) {
    return home;
  }

  return null;
}
