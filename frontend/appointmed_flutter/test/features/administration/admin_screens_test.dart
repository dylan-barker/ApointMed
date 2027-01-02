import 'package:appointmed_flutter/features/authentication/domain/app_role.dart';
import 'package:appointmed_flutter/core/widgets/app_card.dart';
import 'package:appointmed_flutter/core/widgets/app_text_field.dart';
import 'package:flutter/material.dart';
import 'package:flutter_test/flutter_test.dart';

import '../../support/fake_auth_repository.dart';
import '../../support/fake_clinic_backend.dart';
import '../../support/test_app.dart';

Future<void> _pumpAdmin(
  WidgetTester tester,
  FakeClinicBackend backend, {
  Set<String> permissions = const {
    'users.manage',
    'roles.manage',
    'doctors.manage',
    'services.manage',
    'resources.manage',
    'schedules.manage',
    'holidays.manage',
    'booking-policies.manage',
    'bookings.read',
    'reports.read',
    'privacy.manage',
  },
}) async {
  await pumpTestApp(
    tester,
    authRepository: FakeAuthRepository(
      restoredUser: testUser(
        email: 'admin@example.com',
        firstName: 'Ada',
        lastName: 'Admin',
        roles: {AppRole.administrator},
        permissions: permissions,
      ),
    ),
    clinicBackend: backend,
  );
}

Finder _field(String label) => find.descendant(
  of: find.widgetWithText(AppTextField, label),
  matching: find.byType(TextField),
);

Future<void> _tap(WidgetTester tester, Finder finder) async {
  await tester.ensureVisible(finder);
  await tester.pumpAndSettle();
  await tester.tap(finder);
  await tester.pumpAndSettle();
}

Finder _sheetButton(String label) => find.descendant(
  of: find.byType(AlertDialog),
  matching: find.widgetWithText(FilledButton, label),
);

void main() {
  testWidgets('admin overview groups links into panels', (tester) async {
    await _pumpAdmin(tester, FakeClinicBackend());

    expect(find.text('Day to day'), findsOneWidget);
    expect(find.text('Clinic setup'), findsOneWidget);
    expect(find.text('People and records'), findsOneWidget);
    expect(find.text('Bookings'), findsOneWidget);
    expect(find.text('Doctors'), findsOneWidget);
    expect(find.text('Privacy requests'), findsOneWidget);
    expect(find.text('Review and manage appointments.'), findsNothing);
    expect(find.text('01'), findsNothing);
  });

  testWidgets('admin overview hides empty permission groups', (tester) async {
    await _pumpAdmin(
      tester,
      FakeClinicBackend(),
      permissions: const {'bookings.read'},
    );

    expect(find.text('Day to day'), findsOneWidget);
    expect(find.text('Bookings'), findsOneWidget);
    expect(find.text('Clinic setup'), findsNothing);
    expect(find.text('People and records'), findsNothing);
    expect(find.text('Doctors'), findsNothing);
  });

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

  testWidgets('admin adds an administrator from the users screen', (
    tester,
  ) async {
    final backend = FakeClinicBackend();
    await _pumpAdmin(tester, backend);

    await _tap(tester, find.text('Users'));
    expect(find.text('Add administrator'), findsWidgets);

    await _tap(tester, find.widgetWithText(FilledButton, 'Add administrator'));
    await tester.enterText(_field('Email'), 'grace@example.com');
    await tester.enterText(_field('Temporary password'), 'Grace#Passw0rd!');
    await tester.enterText(_field('First name'), 'Grace');
    await tester.enterText(_field('Last name'), 'Hopper');
    await _tap(
      tester,
      find.widgetWithText(FilledButton, 'Create administrator'),
    );

    expect(find.text('Grace Hopper'), findsOneWidget);
    expect(
      backend.users.any((user) => user['email'] == 'grace@example.com'),
      isTrue,
    );
  });

  testWidgets('admin cannot deactivate the last administrator', (tester) async {
    final backend = FakeClinicBackend();
    await _pumpAdmin(tester, backend);

    await _tap(tester, find.text('Users'));
    await _tap(tester, find.widgetWithText(TextButton, 'Deactivate'));

    expect(
      find.text('At least one active administrator must remain.'),
      findsOneWidget,
    );
    expect(
      backend.users.singleWhere(
        (user) => user['email'] == 'admin@example.com',
      )['isActive'],
      isTrue,
    );
  });

  testWidgets('admin updates the booking policy', (tester) async {
    final backend = FakeClinicBackend();
    await _pumpAdmin(tester, backend);

    await _tap(tester, find.text('Booking policy'));
    await tester.enterText(_field('Slot interval (minutes)'), '30');
    await _tap(
      tester,
      find.widgetWithText(FilledButton, 'Save booking policy'),
    );

    expect(backend.bookingPolicy['slotIntervalMinutes'], 30);
    expect(find.text('Booking policy saved.'), findsOneWidget);
  });

  testWidgets('admin adds a clinic holiday', (tester) async {
    final backend = FakeClinicBackend();
    await _pumpAdmin(tester, backend);

    await _tap(tester, find.text('Holidays'));
    await _tap(tester, find.widgetWithText(FilledButton, 'Add holiday'));
    await tester.enterText(_field('Date'), '2027-12-25');
    await tester.enterText(_field('Name'), 'Christmas Day');
    await _tap(tester, _sheetButton('Add holiday'));

    expect(find.text('Christmas Day'), findsOneWidget);
    expect(backend.holidays.single['date'], '2027-12-25');
  });

  testWidgets('admin adds a blocked period for a doctor', (tester) async {
    final backend = FakeClinicBackend();
    await _pumpAdmin(tester, backend);

    await _tap(tester, find.text('Blocked periods'));
    await _tap(tester, find.widgetWithText(FilledButton, 'Add blocked period'));
    await tester.enterText(_field('Start date'), '2027-02-01');
    await tester.enterText(_field('Start time'), '09:00');
    await tester.enterText(_field('End date'), '2027-02-01');
    await tester.enterText(_field('End time'), '12:00');
    await tester.enterText(_field('Reason'), 'Team training');
    await _tap(tester, _sheetButton('Add blocked period'));

    expect(find.text('Team training'), findsOneWidget);
    expect(backend.blockedPeriods['doc-1']!.single['reason'], 'Team training');
  });

  testWidgets('admin adds a schedule exception for a doctor', (tester) async {
    final backend = FakeClinicBackend();
    await _pumpAdmin(tester, backend);

    await _tap(tester, find.text('Schedule exceptions'));
    await _tap(
      tester,
      find.widgetWithText(FilledButton, 'Add schedule exception'),
    );
    await tester.enterText(_field('Date'), '2027-02-02');
    await tester.enterText(_field('Start time'), '10:00');
    await tester.enterText(_field('End time'), '12:00');
    await tester.enterText(_field('Reason (optional)'), 'Short day');
    await _tap(tester, _sheetButton('Add schedule exception'));

    expect(find.textContaining('Short day'), findsOneWidget);
    expect(
      backend.scheduleExceptions['doc-1']!.single['startTime'],
      '10:00:00',
    );
  });

  testWidgets('admin changes role permissions', (tester) async {
    final backend = FakeClinicBackend();
    await _pumpAdmin(tester, backend);

    await _tap(tester, find.text('Roles & permissions'));
    final adminCard = find.ancestor(
      of: find.text('Administrator'),
      matching: find.byType(AppCard),
    );
    final reportsPermission = find.descendant(
      of: adminCard.first,
      matching: find.widgetWithText(CheckboxListTile, 'reports.read'),
    );
    await _tap(tester, reportsPermission);
    await _tap(
      tester,
      find.widgetWithText(FilledButton, 'Save administrator permissions'),
    );

    final adminRole = backend.roles.singleWhere(
      (role) => role['name'] == 'Administrator',
    );
    expect(adminRole['permissions'], isNot(contains('reports.read')));
    expect(find.text('Administrator permissions saved.'), findsOneWidget);
  });

  testWidgets('admin views report figures for seeded bookings', (tester) async {
    final backend = FakeClinicBackend();
    backend.workingHours['doc-1'] = [
      {
        'id': 'wh-report',
        'doctorId': 'doc-1',
        'dayOfWeek': 'Monday',
        'startTime': '09:00:00',
        'endTime': '12:00:00',
        'isActive': true,
      },
    ];
    backend.addExternalBooking(
      date: '2027-03-01',
      time: '09:00',
      status: 'Completed',
    );
    backend.addExternalBooking(
      date: '2027-03-01',
      time: '10:00',
      status: 'NoShow',
    );
    backend.addExternalBooking(
      date: '2027-03-01',
      time: '11:00',
      status: 'Cancelled',
    );
    backend.addExternalBooking(
      date: '2027-03-01',
      time: '11:30',
      status: 'Pending',
    );
    await _pumpAdmin(tester, backend);

    await _tap(tester, find.text('Reports'));
    await tester.enterText(_field('From'), '2027-03-01');
    await tester.enterText(_field('To'), '2027-03-01');
    await _tap(tester, find.widgetWithText(FilledButton, 'Run report'));

    expect(find.text('4'), findsOneWidget);
    expect(find.text('25.0%'), findsNWidgets(2));
    expect(find.text('50.0%'), findsOneWidget);
    expect(find.text('50.0% utilisation'), findsOneWidget);
    expect(find.text('Awaiting confirmation'), findsOneWidget);
    expect(find.text('Missed'), findsOneWidget);
    expect(find.text('Nandi Naidoo'), findsOneWidget);
    expect(find.text('Consultation'), findsOneWidget);
    final reportRequest = backend.requests
        .where((request) => request.path == '/api/admin/reports')
        .last;
    expect(reportRequest.queryParameters['from'], '2027-03-01');
    expect(reportRequest.queryParameters['to'], '2027-03-01');
  });
}
