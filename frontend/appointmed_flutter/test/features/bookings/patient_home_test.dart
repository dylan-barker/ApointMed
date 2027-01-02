import 'package:appointmed_flutter/core/utils/clinic_time.dart';
import 'package:appointmed_flutter/features/authentication/domain/app_role.dart';
import 'package:appointmed_flutter/features/bookings/presentation/widgets/status_badge.dart';
import 'package:flutter/material.dart';
import 'package:flutter_test/flutter_test.dart';

import '../../support/fake_auth_repository.dart';
import '../../support/fake_clinic_backend.dart';
import '../../support/test_app.dart';

Future<void> _pumpPatient(
  WidgetTester tester,
  FakeClinicBackend backend,
) async {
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
}

void _setSurface(WidgetTester tester, Size size) {
  tester.view.physicalSize = size;
  tester.view.devicePixelRatio = 1;
  addTearDown(tester.view.resetPhysicalSize);
  addTearDown(tester.view.resetDevicePixelRatio);
}

void main() {
  testWidgets('patient home groups up to four upcoming appointments by date', (
    tester,
  ) async {
    _setSurface(tester, const Size(1200, 800));
    final backend = FakeClinicBackend();
    final firstDate = backend.firstAvailableDate();
    final secondDate = ClinicTime.dateKey(
      DateTime.parse(firstDate).add(const Duration(days: 1)),
    );
    backend.addExternalBooking(
      date: firstDate,
      time: '09:00',
      status: 'Pending',
    );
    backend.addExternalBooking(
      date: firstDate,
      time: '10:30',
      status: 'Confirmed',
    );
    backend.addExternalBooking(date: secondDate, time: '11:00');
    backend.addExternalBooking(date: secondDate, time: '12:00');
    backend.addExternalBooking(date: secondDate, time: '13:00');
    await _pumpPatient(tester, backend);

    expect(find.text('Upcoming appointments'), findsOneWidget);
    expect(
      find.text(
        ClinicTime.longDate(
          ClinicTime.atLocalDate(firstDate, backend.timeZoneId),
        ),
      ),
      findsOneWidget,
    );
    expect(
      find.text(
        ClinicTime.longDate(
          ClinicTime.atLocalDate(secondDate, backend.timeZoneId),
        ),
      ),
      findsOneWidget,
    );
    expect(find.byType(BookingStatusBadge), findsNWidgets(4));
    expect(find.text('13:00'), findsNothing);

    await tester.tap(find.text('09:00'));
    await tester.pumpAndSettle();
    expect(find.text('Appointment'), findsOneWidget);
  });

  testWidgets('patient home stacks the book button below on phones', (
    tester,
  ) async {
    _setSurface(tester, const Size(400, 800));
    await _pumpPatient(tester, FakeClinicBackend());

    final greeting = tester.getRect(find.text('Hello, Pia'));
    final button = tester.getRect(
      find.widgetWithText(FilledButton, 'Book appointment'),
    );
    expect(button.top, greaterThan(greeting.bottom));
    expect(button.left, 16);
    expect(button.right, 384);
  });

  testWidgets(
    'patient home puts the book button beside the greeting on wide screens',
    (tester) async {
      _setSurface(tester, const Size(1200, 800));
      await _pumpPatient(tester, FakeClinicBackend());

      final greeting = tester.getRect(find.text('Hello, Pia'));
      final button = tester.getRect(
        find.widgetWithText(FilledButton, 'Book appointment'),
      );
      expect(button.left, greaterThan(greeting.right));
      expect(button.top, lessThan(greeting.bottom));
    },
  );
}
