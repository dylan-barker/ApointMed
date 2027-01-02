import 'package:appointmed_flutter/app/shell/app_shell.dart';
import 'package:appointmed_flutter/features/authentication/domain/app_role.dart';
import 'package:flutter/material.dart';
import 'package:flutter_test/flutter_test.dart';

import '../support/fake_auth_repository.dart';
import '../support/test_app.dart';

void _setSurface(WidgetTester tester, Size size) {
  tester.view.physicalSize = size;
  tester.view.devicePixelRatio = 1;
  addTearDown(tester.view.resetPhysicalSize);
  addTearDown(tester.view.resetDevicePixelRatio);
}

void main() {
  for (final width in [400.0, 800.0, 1200.0]) {
    testWidgets('signed-in shell renders at width ${width.toInt()}', (
      tester,
    ) async {
      _setSurface(tester, Size(width, 800));
      final repository = FakeAuthRepository(
        restoredUser: testUser(roles: {AppRole.patient}),
      );
      await pumpTestApp(tester, authRepository: repository);

      expect(find.text('You have no upcoming appointments'), findsOneWidget);
      expect(tester.takeException(), isNull);
    });
  }

  testWidgets('mobile width uses a bottom navigation bar', (tester) async {
    _setSurface(tester, const Size(400, 800));
    await pumpTestApp(
      tester,
      authRepository: FakeAuthRepository(
        restoredUser: testUser(roles: {AppRole.patient}),
      ),
    );

    expect(find.byType(NavigationBar), findsOneWidget);
    expect(find.byType(NavigationRail), findsNothing);
  });

  testWidgets('tablet width uses a compact navigation rail', (tester) async {
    _setSurface(tester, const Size(800, 800));
    await pumpTestApp(
      tester,
      authRepository: FakeAuthRepository(
        restoredUser: testUser(roles: {AppRole.patient}),
      ),
    );

    final rail = tester.widget<NavigationRail>(find.byType(NavigationRail));
    expect(find.byType(NavigationBar), findsNothing);
    expect(rail.extended, isFalse);
  });

  testWidgets('desktop width uses a top navigation bar', (tester) async {
    _setSurface(tester, const Size(1200, 800));
    await pumpTestApp(
      tester,
      authRepository: FakeAuthRepository(
        restoredUser: testUser(roles: {AppRole.administrator}),
      ),
    );

    expect(find.byKey(const Key('desktop-top-nav')), findsOneWidget);
    expect(find.byType(NavigationRail), findsNothing);
    expect(find.byType(NavigationBar), findsNothing);
    expect(find.text('AppointMed'), findsOneWidget);
    expect(find.text('Clinic overview'), findsOneWidget);
    expect(tester.takeException(), isNull);
  });

  testWidgets('mobile account tab signs out after confirmation', (
    tester,
  ) async {
    _setSurface(tester, const Size(400, 800));
    final repository = FakeAuthRepository(
      restoredUser: testUser(
        email: 'patient@example.com',
        firstName: 'Pia',
        lastName: 'Patient',
        roles: {AppRole.administrator},
      ),
    );
    await pumpTestApp(tester, authRepository: repository);

    await tester.tap(find.text('Account'));
    await tester.pumpAndSettle();

    expect(find.text('Pia Patient'), findsOneWidget);
    expect(find.text('patient@example.com'), findsOneWidget);
    expect(find.text('Appearance'), findsOneWidget);
    expect(find.text('Administrator'), findsOneWidget);

    final signOutButton = find.widgetWithText(OutlinedButton, 'Sign out');
    await tester.ensureVisible(signOutButton);
    await tester.pumpAndSettle();
    await tester.tap(signOutButton);
    await tester.pumpAndSettle();
    expect(find.text('Sign out?'), findsOneWidget);

    // Cancel keeps the session.
    await tester.tap(find.widgetWithText(TextButton, 'Cancel'));
    await tester.pumpAndSettle();
    expect(repository.logoutCalls, 0);
    expect(find.text('Pia Patient'), findsOneWidget);

    await tester.tap(signOutButton);
    await tester.pumpAndSettle();
    await tester.tap(find.widgetWithText(FilledButton, 'Sign out'));
    await tester.pumpAndSettle();

    expect(repository.logoutCalls, 1);
    expect(
      find.text('Welcome back. Sign in to manage your appointments.'),
      findsOneWidget,
    );
  });

  testWidgets('theme can be changed from the shell menu', (tester) async {
    _setSurface(tester, const Size(400, 800));
    final store = InMemorySettingsStore();
    await pumpTestApp(
      tester,
      authRepository: FakeAuthRepository(restoredUser: testUser()),
      settingsStore: store,
    );

    await tester.tap(find.byTooltip('Theme'));
    await tester.pumpAndSettle();
    await tester.tap(
      find.widgetWithText(CheckedPopupMenuItem<ThemeMode>, 'Dark'),
    );
    await tester.pumpAndSettle();

    expect(store.mode, ThemeMode.dark);
  });

  test('role destinations expose the right sections', () {
    expect(destinationsForRole(AppRole.patient).map((d) => d.label), [
      'Home',
      'Appointments',
      'Profile',
    ]);
    expect(destinationsForRole(AppRole.doctor).map((d) => d.label), [
      'Schedule',
      'Account',
    ]);
    expect(destinationsForRole(AppRole.administrator).map((d) => d.label), [
      'Overview',
      'Account',
    ]);
  });

  test('selectedDestinationIndex prefers exact matches and nested paths', () {
    final destinations = destinationsForRole(AppRole.doctor);
    expect(selectedDestinationIndex('/doctor', destinations), 0);
    expect(selectedDestinationIndex('/doctor/account', destinations), 1);
    expect(selectedDestinationIndex('/doctor/account/edit', destinations), 1);
    expect(selectedDestinationIndex('/unknown', destinations), 0);
  });
}
