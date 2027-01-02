import 'package:appointmed_flutter/core/errors/api_exception.dart';
import 'package:appointmed_flutter/features/authentication/domain/app_role.dart';
import 'package:flutter/material.dart';
import 'package:flutter_test/flutter_test.dart';

import '../../support/fake_auth_repository.dart';
import '../../support/test_app.dart';

Future<void> _tap(WidgetTester tester, Finder finder) async {
  await tester.ensureVisible(finder);
  await tester.pumpAndSettle();
  await tester.tap(finder);
}

void main() {
  testWidgets('desktop sign-in fits the wide layout', (tester) async {
    tester.view.physicalSize = const Size(1200, 800);
    tester.view.devicePixelRatio = 1;
    addTearDown(tester.view.resetPhysicalSize);
    addTearDown(tester.view.resetDevicePixelRatio);
    await pumpTestApp(tester, authRepository: FakeAuthRepository());

    expect(find.text('Sign in'), findsWidgets);
    expect(
      find.text('Book and manage your clinic appointments'),
      findsOneWidget,
    );
    expect(find.textContaining('A quieter way'), findsNothing);
    expect(find.textContaining('gathered in one calm place'), findsNothing);
    expect(find.byType(TextField), findsNWidgets(2));
    expect(tester.takeException(), isNull);
  });

  testWidgets('login signs in and lands on the role home', (tester) async {
    final repository = FakeAuthRepository(
      loginUser: testUser(
        email: 'doctor@example.com',
        firstName: 'Dana',
        lastName: 'Doctor',
        roles: {AppRole.doctor},
      ),
    );
    await pumpTestApp(tester, authRepository: repository);

    await tester.enterText(find.byType(TextField).at(0), 'doctor@example.com');
    await tester.enterText(find.byType(TextField).at(1), 'Password123!');
    await _tap(tester, find.widgetWithText(FilledButton, 'Sign in'));
    await tester.pumpAndSettle();

    expect(repository.lastLoginEmail, 'doctor@example.com');
    expect(repository.lastLoginPassword, 'Password123!');
    expect(find.text("Today's schedule"), findsOneWidget);
    expect(find.text('Welcome, Dr Doctor'), findsOneWidget);
  });

  testWidgets('login shows the API error banner', (tester) async {
    final repository = FakeAuthRepository(
      loginError: const ApiException(
        kind: ApiErrorKind.unauthorized,
        code: 'invalid_credentials',
        message: 'The email or password is incorrect.',
        statusCode: 401,
      ),
    );
    await pumpTestApp(tester, authRepository: repository);

    await tester.enterText(find.byType(TextField).at(0), 'patient@example.com');
    await tester.enterText(find.byType(TextField).at(1), 'WrongPassword1!');
    await _tap(tester, find.widgetWithText(FilledButton, 'Sign in'));
    await tester.pumpAndSettle();

    expect(find.text('The email or password is incorrect.'), findsOneWidget);
    expect(
      find.text('Welcome back. Sign in to manage your appointments.'),
      findsOneWidget,
    );
  });

  testWidgets('login validates an empty email before calling the API', (
    tester,
  ) async {
    final repository = FakeAuthRepository();
    await pumpTestApp(tester, authRepository: repository);

    await _tap(tester, find.widgetWithText(FilledButton, 'Sign in'));
    await tester.pump();

    expect(find.text('Enter your email address.'), findsOneWidget);
    expect(find.text('Enter your password.'), findsOneWidget);
    expect(repository.lastLoginEmail, isNull);
  });

  testWidgets('register highlights missing fields and consent', (tester) async {
    final repository = FakeAuthRepository();
    await pumpTestApp(tester, authRepository: repository);

    await _tap(tester, find.widgetWithText(TextButton, 'Create account'));
    await tester.pumpAndSettle();
    expect(find.text('Create your account'), findsOneWidget);

    await _tap(tester, find.widgetWithText(FilledButton, 'Create account'));
    await tester.pump();

    expect(find.text('Enter your first name.'), findsOneWidget);
    expect(find.text('Enter your last name.'), findsOneWidget);
    expect(find.text('Enter your email address.'), findsOneWidget);
    expect(find.text('Enter a password.'), findsOneWidget);
    expect(find.text('Confirm your password.'), findsOneWidget);
    expect(
      find.text('Privacy consent is required to register.'),
      findsOneWidget,
    );
    expect(repository.lastRegisterEmail, isNull);
  });

  testWidgets('register submits consent and signs the new patient in', (
    tester,
  ) async {
    final repository = FakeAuthRepository(
      registerUser: testUser(
        email: 'nina@example.com',
        firstName: 'Nina',
        lastName: 'New',
        roles: {AppRole.patient},
      ),
    );
    await pumpTestApp(tester, authRepository: repository);

    await _tap(tester, find.widgetWithText(TextButton, 'Create account'));
    await tester.pumpAndSettle();

    final fields = find.byType(TextField);
    await tester.enterText(fields.at(0), 'Nina');
    await tester.enterText(fields.at(1), 'New');
    await tester.enterText(fields.at(2), 'nina@example.com');
    await tester.enterText(fields.at(3), 'ValidPassword1!');
    await tester.enterText(fields.at(4), 'ValidPassword1!');
    await _tap(tester, find.byType(Checkbox));
    await tester.pump();
    await _tap(tester, find.widgetWithText(FilledButton, 'Create account'));
    await tester.pumpAndSettle();

    expect(repository.lastRegisterEmail, 'nina@example.com');
    expect(repository.lastPrivacyConsent, isTrue);
    expect(find.text('Hello, Nina'), findsOneWidget);
  });

  testWidgets('forgot password shows the neutral confirmation', (tester) async {
    final repository = FakeAuthRepository();
    await pumpTestApp(tester, authRepository: repository);

    await _tap(tester, find.widgetWithText(TextButton, 'Forgot password?'));
    await tester.pumpAndSettle();
    await tester.enterText(find.byType(TextField), 'patient@example.com');
    await _tap(tester, find.widgetWithText(FilledButton, 'Send reset link'));
    await tester.pumpAndSettle();

    expect(repository.lastForgotEmail, 'patient@example.com');
    expect(find.text('Check your email'), findsOneWidget);
    expect(
      find.textContaining('If an account exists for that email'),
      findsOneWidget,
    );
  });

  testWidgets('a reset deep link opens the reset form and completes', (
    tester,
  ) async {
    final repository = FakeAuthRepository();
    final deepLinks = FakeDeepLinkService(
      initialLink: Uri.parse(
        'appointmed://reset-password?email=anna%40example.com&token=reset-token',
      ),
    );
    addTearDown(deepLinks.close);
    await pumpTestApp(tester, authRepository: repository, deepLinks: deepLinks);

    expect(find.text('Choose a new password'), findsOneWidget);
    expect(find.text('For anna@example.com'), findsOneWidget);

    final fields = find.byType(TextField);
    await tester.enterText(fields.at(0), 'NewPassword123!');
    await tester.enterText(fields.at(1), 'NewPassword123!');
    await _tap(tester, find.widgetWithText(FilledButton, 'Update password'));
    await tester.pumpAndSettle();

    expect(repository.lastResetEmail, 'anna@example.com');
    expect(repository.lastResetToken, 'reset-token');
    expect(repository.lastResetPassword, 'NewPassword123!');
    expect(find.text('Your password has been changed'), findsOneWidget);
  });

  testWidgets('a reset link without parameters explains how to get one', (
    tester,
  ) async {
    final deepLinks = FakeDeepLinkService(
      initialLink: Uri.parse('appointmed://reset-password'),
    );
    addTearDown(deepLinks.close);
    await pumpTestApp(
      tester,
      authRepository: FakeAuthRepository(),
      deepLinks: deepLinks,
    );

    expect(find.text('This reset link is incomplete'), findsOneWidget);
    expect(find.text('Request a new link'), findsOneWidget);
  });

  testWidgets('an expired reset token offers a new link request', (
    tester,
  ) async {
    final repository = FakeAuthRepository(
      resetError: const ApiException(
        kind: ApiErrorKind.validation,
        code: 'invalid_reset_token',
        message: 'This reset link is invalid or has expired.',
        statusCode: 400,
      ),
    );
    final deepLinks = FakeDeepLinkService(
      initialLink: Uri.parse(
        'appointmed://reset-password?email=anna%40example.com&token=expired-token',
      ),
    );
    addTearDown(deepLinks.close);
    await pumpTestApp(tester, authRepository: repository, deepLinks: deepLinks);

    final fields = find.byType(TextField);
    await tester.enterText(fields.at(0), 'NewPassword123!');
    await tester.enterText(fields.at(1), 'NewPassword123!');
    await _tap(tester, find.widgetWithText(FilledButton, 'Update password'));
    await tester.pumpAndSettle();

    expect(
      find.text('This reset link is invalid or has expired.'),
      findsOneWidget,
    );
    expect(
      find.widgetWithText(TextButton, 'Request a new link'),
      findsOneWidget,
    );
  });

  testWidgets('a live deep link navigates from sign in to reset password', (
    tester,
  ) async {
    final deepLinks = FakeDeepLinkService();
    addTearDown(deepLinks.close);
    await pumpTestApp(
      tester,
      authRepository: FakeAuthRepository(),
      deepLinks: deepLinks,
    );
    expect(
      find.text('Welcome back. Sign in to manage your appointments.'),
      findsOneWidget,
    );

    deepLinks.emit(
      Uri.parse(
        'appointmed://reset-password?email=live%40example.com&token=live-token',
      ),
    );
    await tester.pumpAndSettle();

    expect(find.text('Choose a new password'), findsOneWidget);
    expect(find.text('For live@example.com'), findsOneWidget);
  });

  testWidgets('password visibility toggle switches the field', (tester) async {
    await pumpTestApp(tester, authRepository: FakeAuthRepository());
    final passwordField = tester.widget<TextField>(
      find.byType(TextField).at(1),
    );
    expect(passwordField.obscureText, isTrue);

    await _tap(tester, find.byTooltip('Show password'));
    await tester.pump();

    final revealed = tester.widget<TextField>(find.byType(TextField).at(1));
    expect(revealed.obscureText, isFalse);
    expect(find.byTooltip('Hide password'), findsOneWidget);
  });
}
