import 'package:appointmed_flutter/app/config/app_config.dart';
import 'package:flutter_test/flutter_test.dart';

import 'support/fake_auth_repository.dart';
import 'support/test_app.dart';

void main() {
  test('defaults to dev configuration', () {
    final config = AppConfig.fromEnvironment();

    expect(config.environment, AppEnvironment.dev);
    expect(config.apiBaseUrl, Uri.parse('http://localhost:5080'));
  });

  testWidgets('app boots to sign in without a session', (tester) async {
    await pumpTestApp(tester, authRepository: FakeAuthRepository());

    expect(find.text('AppointMed'), findsOneWidget);
    expect(
      find.text('Welcome back. Sign in to manage your appointments.'),
      findsOneWidget,
    );
  });
}
