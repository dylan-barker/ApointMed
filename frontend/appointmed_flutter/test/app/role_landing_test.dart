import 'dart:async';

import 'package:appointmed_flutter/features/authentication/domain/app_role.dart';
import 'package:flutter_test/flutter_test.dart';

import '../support/fake_auth_repository.dart';
import '../support/test_app.dart';

void main() {
  testWidgets('patient restores to the patient home', (tester) async {
    final repository = FakeAuthRepository(
      restoredUser: testUser(firstName: 'Pia', roles: {AppRole.patient}),
    );

    await pumpTestApp(tester, authRepository: repository);

    expect(find.text('Hello, Pia'), findsOneWidget);
    expect(find.text('You have no upcoming appointments'), findsOneWidget);
    expect(find.text('Today\'s schedule'), findsNothing);
    expect(find.text('Clinic overview'), findsNothing);
  });

  testWidgets('doctor restores to the doctor schedule', (tester) async {
    final repository = FakeAuthRepository(
      restoredUser: testUser(
        firstName: 'Dana',
        lastName: 'Doctor',
        roles: {AppRole.doctor},
      ),
    );

    await pumpTestApp(tester, authRepository: repository);

    expect(find.text("Today's schedule"), findsOneWidget);
    expect(find.text('Welcome, Dr Doctor'), findsOneWidget);
    expect(find.text('Clinic overview'), findsNothing);
  });

  testWidgets('administrator restores to the admin overview', (tester) async {
    final repository = FakeAuthRepository(
      restoredUser: testUser(
        firstName: 'Ada',
        lastName: 'Admin',
        roles: {AppRole.administrator},
      ),
    );

    await pumpTestApp(tester, authRepository: repository);

    expect(find.text('Clinic overview'), findsOneWidget);
    expect(find.text('Signed in as Ada Admin'), findsOneWidget);
    expect(find.text("Today's schedule"), findsNothing);
  });

  testWidgets('without a session the app opens on sign in', (tester) async {
    final repository = FakeAuthRepository();

    await pumpTestApp(tester, authRepository: repository);

    expect(find.text('Sign in'), findsWidgets);
    expect(
      find.text('Welcome back. Sign in to manage your appointments.'),
      findsOneWidget,
    );
  });

  testWidgets('session expiry while signed in returns to sign in', (
    tester,
  ) async {
    final expired = StreamController<void>.broadcast();
    addTearDown(expired.close);
    final repository = FakeAuthRepository(
      restoredUser: testUser(roles: {AppRole.patient}),
    );

    await pumpTestApp(
      tester,
      authRepository: repository,
      sessionExpired: expired.stream,
    );
    expect(find.text('You have no upcoming appointments'), findsOneWidget);

    expired.add(null);
    await tester.pumpAndSettle();

    expect(
      find.text('Welcome back. Sign in to manage your appointments.'),
      findsOneWidget,
    );
  });

  testWidgets('failed restore shows a retry action', (tester) async {
    final repository = FakeAuthRepository(
      restoreError: const FormatException('offline'),
    );

    await pumpTestApp(tester, authRepository: repository);

    expect(find.text("We couldn't restore your session"), findsOneWidget);
    // Non-API failures fall back to the generic message.
    expect(find.text('Something went wrong. Try again.'), findsOneWidget);
  });
}
