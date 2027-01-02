import 'package:appointmed_flutter/core/errors/api_exception.dart';
import 'package:appointmed_flutter/core/errors/problem_details.dart';
import 'package:dio/dio.dart';
import 'package:flutter_test/flutter_test.dart';

void main() {
  final requestOptions = RequestOptions(path: '/api/auth/login');

  test('maps a ProblemDetails validation response with normalized keys', () {
    final exception = ApiException.fromDioException(
      DioException(
        requestOptions: requestOptions,
        type: DioExceptionType.badResponse,
        response: Response<dynamic>(
          requestOptions: requestOptions,
          statusCode: 400,
          data: {
            'type': 'https://example.com/validation',
            'title': 'Validation failed',
            'status': 400,
            'detail': 'One or more validation errors occurred.',
            'code': 'validation_failed',
            'errors': {
              'Email': ['Enter a valid email address.'],
              'Password': ['Too short.', 'Needs a symbol.'],
            },
          },
        ),
      ),
    );

    expect(exception.kind, ApiErrorKind.validation);
    expect(exception.code, 'validation_failed');
    expect(exception.statusCode, 400);
    expect(exception.message, 'One or more validation errors occurred.');
    expect(exception.fieldErrors['email'], ['Enter a valid email address.']);
    expect(exception.fieldErrors['password'], hasLength(2));
    expect(exception.fieldError('EMAIL'), 'Enter a valid email address.');
    expect(exception.isAuthenticationFailure, isTrue);
  });

  test('maps invalid credentials as an authentication failure', () {
    final exception = ApiException.fromDioException(
      DioException(
        requestOptions: requestOptions,
        type: DioExceptionType.badResponse,
        response: Response<dynamic>(
          requestOptions: requestOptions,
          statusCode: 401,
          data: {
            'title': 'Unauthorized',
            'status': 401,
            'detail': 'The email or password is incorrect.',
            'code': 'invalid_credentials',
          },
        ),
      ),
    );

    expect(exception.kind, ApiErrorKind.unauthorized);
    expect(exception.code, 'invalid_credentials');
    expect(exception.message, 'The email or password is incorrect.');
    expect(exception.isUnauthorized, isTrue);
    expect(exception.isAuthenticationFailure, isTrue);
  });

  test('maps connection errors and timeouts without exposing internals', () {
    final network = ApiException.fromDioException(
      DioException(
        requestOptions: requestOptions,
        type: DioExceptionType.connectionError,
      ),
    );
    final timeout = ApiException.fromDioException(
      DioException(
        requestOptions: requestOptions,
        type: DioExceptionType.receiveTimeout,
      ),
    );

    expect(network.kind, ApiErrorKind.network);
    expect(network.code, 'network_unavailable');
    expect(network.message, isNot(contains('localhost')));
    expect(timeout.kind, ApiErrorKind.timeout);
    expect(timeout.code, 'network_timeout');
    expect(network.isAuthenticationFailure, isFalse);
  });

  test('falls back to a safe server message when detail is missing', () {
    final exception = ApiException.fromDioException(
      DioException(
        requestOptions: requestOptions,
        type: DioExceptionType.badResponse,
        response: Response<dynamic>(
          requestOptions: requestOptions,
          statusCode: 500,
          data: {'title': 'Server error'},
        ),
      ),
    );

    expect(exception.kind, ApiErrorKind.server);
    expect(exception.code, 'server_error');
    expect(exception.message, 'The server had a problem. Try again shortly.');
  });

  test('ProblemDetails keeps only non-empty string values', () {
    final details = ProblemDetails.fromJson({
      'title': '  ',
      'detail': 'Not found',
      'status': 404,
      'errors': {
        'Field': ['', 'Required'],
        'Other': 'Single message',
      },
    });

    expect(details.title, isNull);
    expect(details.detail, 'Not found');
    expect(details.status, 404);
    expect(details.errors, {
      'field': ['Required'],
      'other': ['Single message'],
    });
  });
}
