import 'package:appointmed_flutter/features/authentication/domain/app_role.dart';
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

Future<void> _toReview(WidgetTester tester) async {
  await tester.tap(find.text('Book appointment'));
  await tester.pumpAndSettle();
  expect(find.text('Step 1 of 5'), findsOneWidget);
  expect(find.textContaining('0825'), findsNothing);
  expect(find.textContaining('Practice '), findsNothing);

  await tester.tap(find.text('Dr Nandi Naidoo'));
  await tester.pumpAndSettle();
  expect(find.text('Step 2 of 5'), findsOneWidget);

  await tester.tap(find.text('Consultation'));
  await tester.pumpAndSettle();
  expect(find.text('Step 3 of 5'), findsOneWidget);

  await tester.tap(find.text('4 slots').first);
  await tester.pumpAndSettle();
  expect(find.text('Step 4 of 5'), findsOneWidget);

  await tester.tap(find.text('09:00'));
  await tester.pumpAndSettle();
  expect(find.text('Step 5 of 5'), findsOneWidget);
}

Future<void> _tapRequest(WidgetTester tester) async {
  final button = find.widgetWithText(FilledButton, 'Request appointment');
  await tester.ensureVisible(button);
  await tester.pumpAndSettle();
  await tester.tap(button);
  await tester.pumpAndSettle();
}

void main() {
  testWidgets('patient reschedules an appointment from its details', (
    tester,
  ) async {
    final backend = FakeClinicBackend();
    await _pumpPatient(tester, backend);

    await _toReview(tester);
    await _tapRequest(tester);
    final viewAppointments = find.widgetWithText(
      FilledButton,
      'View my appointments',
    );
    await tester.ensureVisible(viewAppointments);
    await tester.pumpAndSettle();
    await tester.tap(viewAppointments);
    await tester.pumpAndSettle();
    await tester.ensureVisible(find.text('Dr Nandi Naidoo'));
    await tester.pumpAndSettle();
    await tester.tap(find.text('Dr Nandi Naidoo'));
    await tester.pumpAndSettle();

    final originalStart = backend.bookings.single['startDateTimeUtc'];
    final reschedule = find.widgetWithText(OutlinedButton, 'Reschedule');
    await tester.ensureVisible(reschedule);
    await tester.pumpAndSettle();
    await tester.tap(reschedule);
    await tester.pumpAndSettle();
    expect(find.text('Choose a new time'), findsOneWidget);

    await tester.tap(find.text('4 slots').first);
    await tester.pumpAndSettle();
    await tester.ensureVisible(find.text('09:00'));
    await tester.pumpAndSettle();
    await tester.tap(find.text('09:00'));
    await tester.pumpAndSettle();

    final requestNewTime = find.widgetWithText(
      FilledButton,
      'Request new time',
    );
    await tester.ensureVisible(requestNewTime);
    await tester.pumpAndSettle();
    await tester.tap(requestNewTime);
    await tester.pumpAndSettle();

    expect(backend.bookings.single['startDateTimeUtc'], isNot(originalStart));
    expect(backend.bookings.single['status'], 'Pending');
    expect(find.text('Appointment'), findsOneWidget);
    expect(find.text('Awaiting confirmation'), findsOneWidget);
  });

  testWidgets('patient books, sees the request, then cancels it', (
    tester,
  ) async {
    final backend = FakeClinicBackend();
    await _pumpPatient(tester, backend);

    await _toReview(tester);
    await _tapRequest(tester);

    expect(find.text('Request sent'), findsOneWidget);
    expect(
      find.text('The clinic will confirm your appointment.'),
      findsOneWidget,
    );
    expect(find.text('Awaiting confirmation'), findsOneWidget);
    expect(backend.bookings, hasLength(1));
    expect(backend.bookings.single['status'], 'Pending');

    final viewAppointments = find.widgetWithText(
      FilledButton,
      'View my appointments',
    );
    await tester.ensureVisible(viewAppointments);
    await tester.pumpAndSettle();
    await tester.tap(viewAppointments);
    await tester.pumpAndSettle();
    expect(find.text('Dr Nandi Naidoo'), findsOneWidget);
    expect(find.text('Awaiting confirmation'), findsOneWidget);

    await tester.ensureVisible(find.text('Dr Nandi Naidoo'));
    await tester.pumpAndSettle();
    await tester.tap(find.text('Dr Nandi Naidoo'));
    await tester.pumpAndSettle();
    expect(find.text('Appointment'), findsOneWidget);

    final cancelButton = find.widgetWithText(
      OutlinedButton,
      'Cancel appointment',
    );
    await tester.ensureVisible(cancelButton);
    await tester.pumpAndSettle();
    await tester.tap(cancelButton);
    await tester.pumpAndSettle();
    expect(find.text('Cancel appointment?'), findsOneWidget);

    await tester.tap(find.widgetWithText(FilledButton, 'Cancel appointment'));
    await tester.pumpAndSettle();

    expect(find.text('Cancelled'), findsOneWidget);
    expect(backend.bookings.single['status'], 'Cancelled');
    expect(find.text('Cancel appointment'), findsNothing);
  });

  testWidgets('slot conflict explains the conflict and shows fresh slots', (
    tester,
  ) async {
    final backend = FakeClinicBackend();
    await _pumpPatient(tester, backend);
    await _toReview(tester);

    backend.addExternalBooking(
      date: backend.firstAvailableDate(),
      time: '09:00',
    );

    await _tapRequest(tester);

    expect(
      find.text('That time was just booked. Choose another.'),
      findsOneWidget,
    );
    expect(find.text('Step 4 of 5'), findsOneWidget);
    expect(find.text('09:00'), findsNothing);
    expect(find.text('10:30'), findsOneWidget);

    await tester.tap(find.text('10:30'));
    await tester.pumpAndSettle();
    await _tapRequest(tester);

    expect(find.text('Request sent'), findsOneWidget);
    final ownBookings = backend.bookings
        .where((booking) => booking['customerId'] == 'cust-1')
        .toList();
    expect(ownBookings, hasLength(1));
    expect(ownBookings.single['status'], 'Pending');
  });

  testWidgets('retrying after a server error reuses the idempotency key', (
    tester,
  ) async {
    final backend = FakeClinicBackend();
    await _pumpPatient(tester, backend);
    await _toReview(tester);
    backend.failNextBookingCreate = true;

    await _tapRequest(tester);
    expect(find.text('The server had a problem.'), findsOneWidget);
    expect(find.text('Step 5 of 5'), findsOneWidget);

    await _tapRequest(tester);
    expect(find.text('Request sent'), findsOneWidget);

    final createCalls = backend.requests
        .where(
          (request) =>
              request.method == 'POST' && request.path == '/api/bookings',
        )
        .toList();
    expect(createCalls, hasLength(2));
    final firstKey = createCalls[0].headers['Idempotency-Key'];
    final secondKey = createCalls[1].headers['Idempotency-Key'];
    expect(firstKey, isNotNull);
    expect(secondKey, firstKey);
    expect(backend.bookings, hasLength(1));
  });
}
