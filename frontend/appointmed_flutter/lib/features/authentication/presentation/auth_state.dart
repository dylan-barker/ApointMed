import 'package:flutter/foundation.dart';

import '../domain/app_user.dart';

enum AuthStatus { unauthenticated, authenticated, failure }

@immutable
class AuthState {
  const AuthState._(this.status, {this.user, this.message});

  const AuthState.unauthenticated() : this._(AuthStatus.unauthenticated);

  const AuthState.authenticated(AppUser user)
    : this._(AuthStatus.authenticated, user: user);

  const AuthState.failure(String message)
    : this._(AuthStatus.failure, message: message);

  final AuthStatus status;
  final AppUser? user;
  final String? message;

  bool get isAuthenticated =>
      status == AuthStatus.authenticated && user != null;
  bool get isUnauthenticated => status == AuthStatus.unauthenticated;
  bool get hasFailure => status == AuthStatus.failure;
}
