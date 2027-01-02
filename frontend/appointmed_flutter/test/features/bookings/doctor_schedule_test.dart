import 'package:appointmed_flutter/core/utils/clinic_time.dart';
import 'package:appointmed_flutter/features/authentication/domain/app_role.dart';
import 'package:flutter/material.dart';
import 'package:flutter_test/flutter_test.dart';

import '../../support/fake_auth_repository.dart';
import '../../support/fake_clinic_backend.dart';
import '../../support/test_app.dart';

void main() {
  testWidgets('doctor confirms a pending request and marks a no-show', (
    tester,
  ) async {
    final backend = FakeClinicBackend();
    final today = ClinicTime.dateKey(ClinicTime.now('Africa/Johannesburg'));
    final booking = backend.addExternalBooking(
      date: today,
      time: '23:30',
      status: 'Pending',
    );
    await pumpTestApp(
      tester,
      authRepository: FakeAuthRepository(
        restoredUser: testUser(
          email: 'nandi@example.com',
          firstName: 'Nandi',
          lastName: 'Naidoo',
          roles: {AppRole.doctor},
        ),
      ),
      clinicBackend: backend,
    );

    expect(find.text("Today's schedule"), findsOneWidget);
    expect(find.text('Awaiting confirmation'), findsOneWidget);
    await tester.tap(find.widgetWithText(FilledButton, 'Confirm'));
    await tester.pumpAndSettle();

    expect(booking['status'], 'Confirmed');
    expect(find.text('Confirmed'), findsOneWidget);

    final noShow = find.widgetWithText(OutlinedButton, 'No-show');
    await tester.ensureVisible(noShow);
    await tester.pumpAndSettle();
    await tester.tap(noShow);
    await tester.pumpAndSettle();
    expect(find.text('Mark as missed?'), findsOneWidget);
    await tester.tap(find.widgetWithText(FilledButton, 'Mark missed'));
    await tester.pumpAndSettle();

    expect(booking['status'], 'NoShow');
    expect(find.text('Missed'), findsOneWidget);
  });
}
