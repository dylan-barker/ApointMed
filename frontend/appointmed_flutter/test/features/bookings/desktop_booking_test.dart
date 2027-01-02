import 'package:appointmed_flutter/features/authentication/domain/app_role.dart';
import 'package:appointmed_flutter/features/bookings/presentation/widgets/appointment_calendar.dart';
import 'package:appointmed_flutter/features/bookings/presentation/widgets/appointment_card.dart';
import 'package:appointmed_flutter/features/doctors/presentation/widgets/doctor_card.dart';
import 'package:flutter/material.dart';
import 'package:flutter_test/flutter_test.dart';

import '../../support/fake_auth_repository.dart';
import '../../support/fake_clinic_backend.dart';
import '../../support/test_app.dart';

void _setSurface(WidgetTester tester, Size size) {
  tester.view.physicalSize = size;
  tester.view.devicePixelRatio = 1;
  addTearDown(tester.view.resetPhysicalSize);
  addTearDown(tester.view.resetDevicePixelRatio);
}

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

void main() {
  testWidgets('desktop booking flow uses a grid, summary panel and completes', (
    tester,
  ) async {
    _setSurface(tester, const Size(1200, 900));
    final backend = FakeClinicBackend();
    final base = backend.doctors.first;
    for (var index = 2; index <= 4; index++) {
      backend.doctors.add({
        ...base,
        'id': 'doc-$index',
        'userId': 'doctor-user-$index',
        'email': 'doctor$index@example.com',
        'firstName': 'Doctor',
        'lastName': 'Number$index',
      });
    }
    await _pumpPatient(tester, backend);

    await tester.tap(find.text('Book appointment'));
    await tester.pumpAndSettle();
    final cards = find.byType(DoctorCard);
    expect(cards, findsNWidgets(4));
    final firstTop = tester.getTopLeft(cards.at(0)).dy;
    expect(tester.getTopLeft(cards.at(1)).dy, firstTop);
    expect(tester.getTopLeft(cards.at(2)).dy, firstTop);
    expect(tester.getTopLeft(cards.at(3)).dy, greaterThan(firstTop));

    await tester.tap(find.text('Dr Nandi Naidoo'));
    await tester.pumpAndSettle();
    await tester.tap(find.text('Consultation'));
    await tester.pumpAndSettle();
    expect(find.text('Booking summary'), findsOneWidget);

    await tester.tap(find.text('4 slots').first);
    await tester.pumpAndSettle();
    expect(find.text('Booking summary'), findsOneWidget);
    await tester.tap(find.text('09:00'));
    await tester.pumpAndSettle();

    final request = find.widgetWithText(FilledButton, 'Request appointment');
    await tester.ensureVisible(request);
    await tester.pumpAndSettle();
    await tester.tap(request);
    await tester.pumpAndSettle();
    expect(find.text('Request sent'), findsOneWidget);
  });

  testWidgets('desktop appointments show a calendar and day cards', (
    tester,
  ) async {
    _setSurface(tester, const Size(1200, 900));
    final backend = FakeClinicBackend();
    final date = backend.firstAvailableDate();
    backend.addExternalBooking(date: date, time: '09:00', status: 'Pending');
    backend.addExternalBooking(date: date, time: '10:30', status: 'Confirmed');
    await _pumpPatient(tester, backend);

    await tester.tap(find.text('Appointments').last);
    await tester.pumpAndSettle();

    expect(find.byType(AppointmentCalendar), findsOneWidget);
    expect(find.byType(AppointmentCard), findsNWidgets(2));
    expect(find.text('Appointment details'), findsNothing);

    final semantics = tester.ensureSemantics();
    await tester.tap(find.bySemanticsLabel(RegExp('no appointments')).first);
    await tester.pumpAndSettle();
    expect(find.text('No appointments on this day'), findsOneWidget);
    expect(find.byType(AppointmentCard), findsNothing);
    semantics.dispose();
    expect(tester.takeException(), isNull);
  });
}
