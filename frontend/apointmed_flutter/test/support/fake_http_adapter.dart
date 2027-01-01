import 'dart:async';
import 'dart:convert';
import 'dart:typed_data';

import 'package:dio/dio.dart';

typedef FakeHttpHandler = FutureOr<ResponseBody> Function(
  RequestOptions options,
);

/// In-memory [HttpClientAdapter] that records every request and lets each test
/// answer it without touching the network.
class FakeHttpAdapter implements HttpClientAdapter {
  FakeHttpAdapter(this._handler);

  final FakeHttpHandler _handler;
  final List<RequestOptions> requests = <RequestOptions>[];

  @override
  Future<ResponseBody> fetch(
    RequestOptions options,
    Stream<Uint8List>? requestStream,
    Future<void>? cancelFuture,
  ) async {
    requests.add(options);
    return _handler(options);
  }

  @override
  void close({bool force = false}) {}
}

ResponseBody jsonResponse(Object? body, {int statusCode = 200}) {
  return ResponseBody.fromString(
    body == null ? '' : jsonEncode(body),
    statusCode,
    headers: {
      Headers.contentTypeHeader: [Headers.jsonContentType],
    },
  );
}

ResponseBody problemResponse({
  required int status,
  required String code,
  required String detail,
  Map<String, List<String>>? errors,
  String title = 'Request failed',
}) {
  return jsonResponse({
    'type': 'https://tools.ietf.org/html/rfc7231#section-6.5.1',
    'title': title,
    'status': status,
    'detail': detail,
    'code': code,
    'errors': ?errors,
  }, statusCode: status);
}

Map<String, dynamic> authPayload({
  String accessToken = 'access-token',
  String refreshToken = 'refresh-token',
  String id = 'user-1',
  String email = 'user@example.com',
  String firstName = 'Test',
  String lastName = 'User',
  List<String> roles = const ['Patient'],
  DateTime? accessExpiry,
  DateTime? refreshExpiry,
}) {
  final now = DateTime.now().toUtc();
  return {
    'accessToken': accessToken,
    'tokenType': 'Bearer',
    'accessTokenExpiresAtUtc':
        (accessExpiry ?? now.add(const Duration(minutes: 15)))
            .toUtc()
            .toIso8601String(),
    'expiresIn': 900,
    'refreshToken': refreshToken,
    'refreshTokenExpiresAtUtc':
        (refreshExpiry ?? now.add(const Duration(days: 7)))
            .toUtc()
            .toIso8601String(),
    'user': {
      'id': id,
      'email': email,
      'firstName': firstName,
      'lastName': lastName,
      'roles': roles,
    },
  };
}

Map<String, dynamic> currentUserPayload({
  String id = 'user-1',
  String email = 'user@example.com',
  String firstName = 'Test',
  String lastName = 'User',
  List<String> roles = const ['Patient'],
  List<String> permissions = const [],
}) {
  return {
    'id': id,
    'email': email,
    'firstName': firstName,
    'lastName': lastName,
    'roles': roles,
    'permissions': permissions,
    'privacyConsentAtUtc': DateTime.utc(2026, 1, 1).toIso8601String(),
    'lastLoginAtUtc': DateTime.utc(2026, 1, 2).toIso8601String(),
  };
}
