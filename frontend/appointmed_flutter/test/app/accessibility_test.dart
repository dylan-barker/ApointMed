import 'package:appointmed_flutter/app/theme/app_theme.dart';
import 'package:appointmed_flutter/app/theme/app_tokens.dart';
import 'package:appointmed_flutter/features/authentication/domain/app_role.dart';
import 'package:flutter/material.dart';
import 'package:flutter_test/flutter_test.dart';

import '../support/fake_auth_repository.dart';
import '../support/fake_clinic_backend.dart';
import '../support/test_app.dart';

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

double _contrast(Color first, Color second) {
  final a = first.computeLuminance();
  final b = second.computeLuminance();
  final lighter = a > b ? a : b;
  final darker = a > b ? b : a;
  return (lighter + 0.05) / (darker + 0.05);
}

void main() {
  test('design status badges and primary actions meet 4.5:1 contrast', () {
    for (final status in [AppStatusColors.light, AppStatusColors.dark]) {
      for (final pair in [
        status.pending,
        status.confirmed,
        status.cancelled,
        status.completed,
        status.noShow,
      ]) {
        expect(_contrast(pair.text, pair.fill), greaterThanOrEqualTo(4.5));
      }
    }
    final light = AppTheme.light();
    final dark = AppTheme.dark();
    expect(
      _contrast(light.colorScheme.onPrimary, light.colorScheme.primary),
      greaterThanOrEqualTo(4.5),
    );
    expect(
      _contrast(dark.colorScheme.onPrimary, dark.colorScheme.primary),
      greaterThanOrEqualTo(4.5),
    );
  });

  testWidgets('patient booking flow tolerates 200% text scaling', (
    tester,
  ) async {
    _setSurface(tester, const Size(400, 800));
    tester.platformDispatcher.textScaleFactorTestValue = 2;
    addTearDown(tester.platformDispatcher.clearTextScaleFactorTestValue);
    final backend = FakeClinicBackend();
    await _pumpPatient(tester, backend);
    await _tapVisible(tester, find.text('Book appointment'));
    expect(tester.takeException(), isNull);
    await _tapVisible(tester, find.text('Dr Nandi Naidoo'));
    await _tapVisible(tester, find.text('Consultation'));
    expect(find.text('Step 3 of 5'), findsOneWidget);
    expect(tester.takeException(), isNull);

    await _tapVisible(tester, find.text('4 slots').first);
    expect(find.text('Step 4 of 5'), findsOneWidget);
    expect(tester.takeException(), isNull);
  });

  testWidgets('patient home with appointments tolerates 200% text scaling', (
    tester,
  ) async {
    _setSurface(tester, const Size(400, 800));
    tester.platformDispatcher.textScaleFactorTestValue = 2;
    addTearDown(tester.platformDispatcher.clearTextScaleFactorTestValue);
    final backend = FakeClinicBackend();
    backend.addExternalBooking(
      date: backend.firstAvailableDate(),
      time: '09:00',
      status: 'Pending',
    );
    await _pumpPatient(tester, backend);

    expect(find.text('Upcoming appointments'), findsOneWidget);
    expect(tester.takeException(), isNull);
  });

  testWidgets('slot and date selectors expose screen reader labels', (
    tester,
  ) async {
    final semantics = tester.ensureSemantics();
    final backend = FakeClinicBackend();
    await _pumpPatient(tester, backend);

    await tester.tap(find.text('Book appointment'));
    await tester.pumpAndSettle();
    await tester.tap(find.text('Dr Nandi Naidoo'));
    await tester.pumpAndSettle();
    await tester.tap(find.text('Consultation'));
    await tester.pumpAndSettle();

    expect(find.bySemanticsLabel(RegExp(r'available, 4 slots')), findsWidgets);
    await tester.tap(find.text('4 slots').first);
    await tester.pumpAndSettle();
    expect(
      find.bySemanticsLabel(RegExp(r'^09:00, .*available$')),
      findsOneWidget,
    );
    semantics.dispose();
  });

  testWidgets('status badge announces its meaning', (tester) async {
    final semantics = tester.ensureSemantics();
    final backend = FakeClinicBackend();
    backend.addExternalBooking(
      date: backend.firstAvailableDate(),
      time: '09:00',
      status: 'Pending',
    );
    await _pumpPatient(tester, backend);

    expect(
      find.bySemanticsLabel(RegExp('Awaiting confirmation')),
      findsOneWidget,
    );
    semantics.dispose();
  });

  for (final size in const [
    Size(400, 800),
    Size(800, 400),
    Size(800, 800),
    Size(1200, 800),
  ]) {
    testWidgets(
      'patient home with a booking fits ${size.width.toInt()}x${size.height.toInt()}',
      (tester) async {
        _setSurface(tester, size);
        final backend = FakeClinicBackend();
        backend.addExternalBooking(
          date: backend.firstAvailableDate(),
          time: '09:00',
        );
        await _pumpPatient(tester, backend);

        expect(find.textContaining('Dr Nandi Naidoo'), findsWidgets);
        expect(tester.takeException(), isNull);
      },
    );
  }
}

Future<void> _tapVisible(WidgetTester tester, Finder finder) async {
  await tester.ensureVisible(finder);
  await tester.pumpAndSettle();
  await tester.tap(finder);
  await tester.pumpAndSettle();
}
