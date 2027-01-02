import 'package:appointmed_flutter/app/router/app_routes.dart';
import 'package:appointmed_flutter/app/router/auth_redirect.dart';
import 'package:appointmed_flutter/features/authentication/domain/app_role.dart';
import 'package:appointmed_flutter/features/authentication/presentation/auth_state.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:flutter_test/flutter_test.dart';

import '../support/fake_auth_repository.dart';

String? _redirect(AsyncValue<AuthState> auth, String location) {
  return resolveAuthRedirect(auth: auth, uri: Uri.parse(location));
}

void main() {
  group('while restoring the session', () {
    final auth = AsyncValue<AuthState>.loading();

    test('waits on the splash route but keeps a reset-password link', () {
      expect(_redirect(auth, '/splash'), isNull);
      expect(_redirect(auth, '/reset-password?token=t'), isNull);
      expect(_redirect(auth, '/login'), '/splash');
      expect(_redirect(auth, '/register'), '/splash');
      expect(_redirect(auth, '/patient'), '/splash');
      expect(_redirect(auth, '/'), '/splash');
    });

    test('allows a reset-password link from a failed restore too', () {
      final failed = AsyncValue<AuthState>.data(
        const AuthState.failure('Offline'),
      );
      expect(_redirect(failed, '/splash'), isNull);
      expect(_redirect(failed, '/reset-password?token=t'), isNull);
      expect(_redirect(failed, '/login'), '/splash');
    });
  });

  group('unauthenticated', () {
    const auth = AsyncData<AuthState>(AuthState.unauthenticated());

    test('redirects protected routes to sign in', () {
      expect(_redirect(auth, '/'), '/login');
      expect(_redirect(auth, '/splash'), '/login');
      expect(_redirect(auth, '/patient'), '/login');
      expect(_redirect(auth, '/doctor/account'), '/login');
      expect(_redirect(auth, '/admin'), '/login');
      expect(_redirect(auth, '/unknown'), '/login');
    });

    test('keeps public auth routes accessible', () {
      expect(_redirect(auth, '/login'), isNull);
      expect(_redirect(auth, '/register'), isNull);
      expect(_redirect(auth, '/forgot-password'), isNull);
      expect(_redirect(auth, '/reset-password?email=a&token=b'), isNull);
    });
  });

  group('authenticated routing by role', () {
    test('patient lands on the patient home and cannot open other roles', () {
      final auth = AsyncData<AuthState>(
        AuthState.authenticated(testUser(roles: {AppRole.patient})),
      );

      expect(_redirect(auth, '/'), AppRoutes.patientHome);
      expect(_redirect(auth, '/splash'), AppRoutes.patientHome);
      expect(_redirect(auth, '/login'), AppRoutes.patientHome);
      expect(_redirect(auth, '/register'), AppRoutes.patientHome);
      expect(_redirect(auth, '/forgot-password'), AppRoutes.patientHome);
      expect(_redirect(auth, '/patient'), isNull);
      expect(_redirect(auth, '/patient/account'), isNull);
      expect(_redirect(auth, '/doctor'), AppRoutes.patientHome);
      expect(_redirect(auth, '/doctor/account'), AppRoutes.patientHome);
      expect(_redirect(auth, '/admin'), AppRoutes.patientHome);
      expect(_redirect(auth, '/reset-password?token=t'), isNull);
    });

    test('doctor lands on the doctor home', () {
      final auth = AsyncData<AuthState>(
        AuthState.authenticated(testUser(roles: {AppRole.doctor})),
      );

      expect(_redirect(auth, '/'), AppRoutes.doctorHome);
      expect(_redirect(auth, '/doctor'), isNull);
      expect(_redirect(auth, '/doctor/account'), isNull);
      expect(_redirect(auth, '/patient'), AppRoutes.doctorHome);
      expect(_redirect(auth, '/admin'), AppRoutes.doctorHome);
    });

    test('administrator lands on the admin home', () {
      final auth = AsyncData<AuthState>(
        AuthState.authenticated(testUser(roles: {AppRole.administrator})),
      );

      expect(_redirect(auth, '/'), AppRoutes.adminHome);
      expect(_redirect(auth, '/admin'), isNull);
      expect(_redirect(auth, '/admin/account'), isNull);
      expect(_redirect(auth, '/patient'), AppRoutes.adminHome);
      expect(_redirect(auth, '/doctor'), AppRoutes.adminHome);
    });

    test('an account with several roles uses the highest precedence role', () {
      final auth = AsyncData<AuthState>(
        AuthState.authenticated(
          testUser(roles: {AppRole.patient, AppRole.doctor}),
        ),
      );
      expect(_redirect(auth, '/'), AppRoutes.doctorHome);

      final admin = AsyncData<AuthState>(
        AuthState.authenticated(
          testUser(roles: {AppRole.patient, AppRole.administrator}),
        ),
      );
      expect(_redirect(admin, '/'), AppRoutes.adminHome);
    });

    test('an account with no known role falls back to the patient home', () {
      final auth = AsyncData<AuthState>(
        AuthState.authenticated(testUser(roles: {})),
      );
      expect(_redirect(auth, '/'), AppRoutes.patientHome);
    });
  });
}
