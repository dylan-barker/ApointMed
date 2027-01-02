import 'package:appointmed_flutter/core/errors/api_exception.dart';
import 'package:appointmed_flutter/features/authentication/presentation/api_form_errors.dart';
import 'package:appointmed_flutter/features/authentication/presentation/auth_validators.dart';
import 'package:flutter_test/flutter_test.dart';

void main() {
  group('AuthValidators.email', () {
    test('requires a value and a valid shape', () {
      expect(AuthValidators.email(null), 'Enter your email address.');
      expect(AuthValidators.email('  '), 'Enter your email address.');
      expect(AuthValidators.email('not-an-email'), isNotNull);
      expect(AuthValidators.email('patient@example.com'), isNull);
      expect(AuthValidators.email('  patient@example.com  '), isNull);
    });
  });

  group('AuthValidators.newPassword', () {
    test('matches the backend password rules', () {
      expect(AuthValidators.newPassword(''), 'Enter a password.');
      expect(
        AuthValidators.newPassword('Short1!'),
        'Password must be at least 12 characters.',
      );
      expect(
        AuthValidators.newPassword('alllowercase123!'),
        'Password must contain at least one uppercase letter.',
      );
      expect(
        AuthValidators.newPassword('ALLUPPERCASE123!'),
        'Password must contain at least one lowercase letter.',
      );
      expect(
        AuthValidators.newPassword('NoDigitsHere!!'),
        'Password must contain at least one digit.',
      );
      expect(
        AuthValidators.newPassword('NoSymbols1234'),
        'Password must contain at least one symbol.',
      );
      expect(AuthValidators.newPassword('ValidPassword1!'), isNull);
    });

    test('rejects passwords over 128 characters', () {
      expect(
        AuthValidators.newPassword('A1!${'a' * 130}'),
        'Password must be 128 characters or fewer.',
      );
    });
  });

  test('loginPassword only checks presence and length', () {
    expect(AuthValidators.loginPassword(''), 'Enter your password.');
    expect(AuthValidators.loginPassword('short'), isNull);
    expect(AuthValidators.loginPassword('a' * 129), 'Password is too long.');
  });

  test('confirmPassword must match the first entry', () {
    expect(AuthValidators.confirmPassword('', 'Password123!'), isNotNull);
    expect(
      AuthValidators.confirmPassword('Different123!', 'Password123!'),
      'Passwords do not match.',
    );
    expect(
      AuthValidators.confirmPassword('Password123!', 'Password123!'),
      isNull,
    );
  });

  test('requiredName trims and limits length', () {
    expect(
      AuthValidators.requiredName(' ', 'first name'),
      'Enter your first name.',
    );
    expect(AuthValidators.requiredName('Nina', 'first name'), isNull);
    expect(AuthValidators.requiredName('a' * 101, 'last name'), isNotNull);
  });

  group('ApiFormErrors', () {
    test('maps normalized validation keys to fields and keeps a banner', () {
      final mapped = ApiFormErrors.fromException(
        const ApiException(
          kind: ApiErrorKind.validation,
          code: 'validation_failed',
          message: 'One or more validation errors occurred.',
          statusCode: 400,
          fieldErrors: {
            'email': ['That email is already registered.'],
            'password': ['Too short.'],
            'unknown': ['Something else.'],
          },
        ),
        knownFields: {'email', 'password'},
      );

      expect(mapped.fields['email'], 'That email is already registered.');
      expect(mapped.fields['password'], 'Too short.');
      expect(mapped.fields.containsKey('unknown'), isFalse);
      expect(mapped.banner, isNull);
    });

    test('maps email_already_registered onto the email field', () {
      final mapped = ApiFormErrors.fromException(
        const ApiException(
          kind: ApiErrorKind.conflict,
          code: 'email_already_registered',
          message: 'An account with this email already exists.',
          statusCode: 409,
        ),
        knownFields: {'email', 'password'},
      );

      expect(
        mapped.fields['email'],
        'An account with this email already exists.',
      );
      expect(mapped.banner, isNull);
    });

    test('uses the message as a banner when no field matches', () {
      final mapped = ApiFormErrors.fromException(
        const ApiException(
          kind: ApiErrorKind.unauthorized,
          code: 'invalid_credentials',
          message: 'The email or password is incorrect.',
          statusCode: 401,
        ),
        knownFields: {'email', 'password'},
      );

      expect(mapped.fields, isEmpty);
      expect(mapped.banner, 'The email or password is incorrect.');
    });
  });
}
