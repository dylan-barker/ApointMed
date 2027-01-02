import 'package:appointmed_flutter/features/authentication/domain/app_role.dart';
import 'package:flutter/material.dart';
import 'package:flutter_test/flutter_test.dart';

import '../../support/fake_auth_repository.dart';
import '../../support/fake_clinic_backend.dart';
import '../../support/test_app.dart';

Future<void> _tap(WidgetTester tester, Finder finder) async {
  await tester.ensureVisible(finder);
  await tester.pumpAndSettle();
  await tester.tap(finder);
}

void main() {
  testWidgets('register screen links to the privacy notice', (tester) async {
    await pumpTestApp(tester, authRepository: FakeAuthRepository());

    await _tap(tester, find.widgetWithText(TextButton, 'Create account'));
    await tester.pumpAndSettle();
    await _tap(
      tester,
      find.widgetWithText(TextButton, 'Read the privacy notice'),
    );
    await tester.pumpAndSettle();

    expect(find.textContaining('AppointMed Privacy Notice'), findsOneWidget);
    expect(tester.takeException(), isNull);
  });

  testWidgets('patient submits a privacy request and sees its status', (
    tester,
  ) async {
    tester.view.physicalSize = const Size(400, 800);
    tester.view.devicePixelRatio = 1;
    addTearDown(tester.view.resetPhysicalSize);
    addTearDown(tester.view.resetDevicePixelRatio);
    final backend = FakeClinicBackend();
    await pumpTestApp(
      tester,
      authRepository: FakeAuthRepository(
        restoredUser: testUser(
          email: 'patient@example.com',
          firstName: 'Pia',
          lastName: 'Patient',
          roles: {AppRole.patient},
        ),
      ),
      clinicBackend: backend,
    );

    await _tap(tester, find.text('Profile'));
    await tester.pumpAndSettle();
    await _tap(
      tester,
      find.widgetWithText(OutlinedButton, 'Privacy and data requests'),
    );
    await tester.pumpAndSettle();
    expect(find.text('Privacy and your data'), findsOneWidget);

    await _tap(
      tester,
      find.widgetWithText(FilledButton, 'Request data access'),
    );
    await tester.pumpAndSettle();

    expect(find.text('Data access request'), findsOneWidget);
    expect(find.textContaining('Received'), findsOneWidget);
    expect(backend.privacyRequests, hasLength(1));
  });

  testWidgets('administrator resolves a pending privacy request', (
    tester,
  ) async {
    tester.view.physicalSize = const Size(1200, 800);
    tester.view.devicePixelRatio = 1;
    addTearDown(tester.view.resetPhysicalSize);
    addTearDown(tester.view.resetDevicePixelRatio);
    final backend = FakeClinicBackend();
    backend.privacyRequests.add({
      'id': 'privacy-1',
      'userId': 'user-1',
      'email': 'patient@example.com',
      'firstName': 'Pia',
      'lastName': 'Patient',
      'type': 'Access',
      'status': 'Received',
      'resolution': null,
      'resolvedAtUtc': null,
      'createdAtUtc': DateTime.now().toUtc().toIso8601String(),
      'updatedAtUtc': DateTime.now().toUtc().toIso8601String(),
    });
    await pumpTestApp(
      tester,
      authRepository: FakeAuthRepository(
        restoredUser: testUser(
          email: 'admin@example.com',
          roles: {AppRole.administrator},
          permissions: {'privacy.manage'},
        ),
      ),
      clinicBackend: backend,
    );

    await _tap(tester, find.text('Privacy requests'));
    await tester.pumpAndSettle();
    expect(find.textContaining('Data access'), findsOneWidget);

    await _tap(tester, find.widgetWithText(FilledButton, 'Mark complete'));
    await tester.pumpAndSettle();
    await tester.enterText(find.byType(TextField), 'Delivered securely.');
    await _tap(tester, find.widgetWithText(FilledButton, 'Save'));
    await tester.pumpAndSettle();

    expect(backend.privacyRequests.single['status'], 'Completed');
    expect(find.textContaining('Completed'), findsOneWidget);
    expect(find.text('Delivered securely.'), findsOneWidget);
  });
}
