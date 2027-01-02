import 'package:appointmed_flutter/features/authentication/domain/app_role.dart';
import 'package:flutter/material.dart';
import 'package:flutter_test/flutter_test.dart';

import '../../support/fake_auth_repository.dart';
import '../../support/fake_clinic_backend.dart';
import '../../support/test_app.dart';

void main() {
  testWidgets('patient views and updates their profile', (tester) async {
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

    await tester.tap(find.text('Profile'));
    await tester.pumpAndSettle();
    expect(find.text('Your profile'), findsOneWidget);

    final fields = find.byType(TextField);
    expect(tester.widget<TextField>(fields.at(0)).controller?.text, 'Pia');
    expect(
      tester.widget<TextField>(fields.at(2)).controller?.text,
      'patient@example.com',
    );

    await tester.enterText(fields.at(0), 'Pia Updated');
    final save = find.widgetWithText(FilledButton, 'Save changes');
    await tester.ensureVisible(save);
    await tester.pumpAndSettle();
    await tester.tap(save);
    await tester.pumpAndSettle();

    expect(find.text('Profile updated.'), findsOneWidget);
    expect(backend.customerProfile['firstName'], 'Pia Updated');
  });
}
