import 'package:apointmed_flutter/app/router/deep_link_mapper.dart';
import 'package:flutter_test/flutter_test.dart';

void main() {
  test('maps a reset-password deep link to the in-app route', () {
    final location = resetPasswordLocationFromUri(
      Uri.parse(
        'apointmed://reset-password?email=anna%40example.com&token=abc123',
      ),
    );

    expect(location, isNotNull);
    final uri = Uri.parse(location!);
    expect(uri.path, '/reset-password');
    expect(uri.queryParameters['email'], 'anna@example.com');
    expect(uri.queryParameters['token'], 'abc123');
  });

  test('accepts uppercase host and path-style links', () {
    expect(
      resetPasswordLocationFromUri(
        Uri.parse('apointmed://RESET-PASSWORD?token=t&email=e%40x.com'),
      ),
      isNotNull,
    );
    expect(
      resetPasswordLocationFromUri(
        Uri.parse('https://app.apointmed.example/reset-password?token=t'),
      ),
      isNotNull,
    );
  });

  test('drops empty parameters and ignores unrelated links', () {
    final location = resetPasswordLocationFromUri(
      Uri.parse('apointmed://reset-password?email=&token='),
    );
    expect(Uri.parse(location!).queryParameters, isEmpty);
    expect(
      resetPasswordLocationFromUri(Uri.parse('apointmed://open?target=home')),
      isNull,
    );
    expect(
      resetPasswordLocationFromUri(Uri.parse('https://example.com/other')),
      isNull,
    );
  });
}
