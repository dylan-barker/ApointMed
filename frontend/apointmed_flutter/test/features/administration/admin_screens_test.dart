import 'package:apointmed_flutter/features/authentication/domain/app_role.dart';
import 'package:flutter/material.dart';
import 'package:flutter_test/flutter_test.dart';

import '../../support/fake_auth_repository.dart';
import '../../support/fake_clinic_backend.dart';
import '../../support/test_app.dart';

Future<void> _pumpAdmin(WidgetTester tester, FakeClinicBackend backend) async {
  await pumpTestApp(
    tester,
    authRepository: FakeAuthRepository(
      restoredUser: testUser(
        email: 'admin@example.com',
        firstName: 'Ada',
        lastName: 'Admin',
        roles: {AppRole.administrator},
      ),
    ),
    clinicBackend: backend,
  );
}

void main() {
  testWidgets('admin adds a resource type from the resources screen', (
    tester,
  ) async {
    final backend = FakeClinicBackend();
    await _pumpAdmin(tester, backend);

    await tester.tap(find.text('Resources'));
    await tester.pumpAndSettle();
    expect(find.text('Resources'), findsWidgets);

    await tester.tap(find.widgetWithText(OutlinedButton, 'Add type'));
    await tester.pumpAndSettle();
    await tester.enterText(find.byType(TextField).first, 'Consulting room');
    await tester.tap(find.widgetWithText(FilledButton, 'Create type'));
    await tester.pumpAndSettle();

    expect(find.text('Consulting room'), findsOneWidget);
    expect(
      backend.resourceTypes.any((type) => type['name'] == 'Consulting room'),
      isTrue,
    );
  });

  testWidgets('admin confirms a pending booking', (tester) async {
    final backend = FakeClinicBackend();
    final booking = backend.addExternalBooking(
      date: backend.firstAvailableDate(),
      time: '09:00',
      status: 'Pending',
    );
    await _pumpAdmin(tester, backend);

    await tester.tap(find.text('Bookings'));
    await tester.pumpAndSettle();
    expect(find.text('Awaiting confirmation'), findsOneWidget);

    final confirm = find.widgetWithText(FilledButton, 'Confirm');
    await tester.ensureVisible(confirm);
    await tester.pumpAndSettle();
    await tester.tap(confirm);
    await tester.pumpAndSettle();

    expect(booking['status'], 'Confirmed');
    expect(find.text('Confirmed'), findsWidgets);
  });
}
