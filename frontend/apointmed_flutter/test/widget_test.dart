import 'package:apointmed_flutter/app/app.dart';
import 'package:apointmed_flutter/app/config/app_config.dart';
import 'package:flutter_test/flutter_test.dart';

void main() {
  testWidgets('renders the app shell', (tester) async {
    await tester.pumpWidget(
      ApointMedApp(
        config: AppConfig(
          environment: AppEnvironment.dev,
          apiBaseUrl: Uri.parse('http://localhost:5080'),
        ),
      ),
    );

    expect(find.text('ApointMed'), findsOneWidget);
  });

  test('defaults to dev configuration', () {
    final config = AppConfig.fromEnvironment();

    expect(config.environment, AppEnvironment.dev);
    expect(config.apiBaseUrl, Uri.parse('http://localhost:5080'));
  });
}
