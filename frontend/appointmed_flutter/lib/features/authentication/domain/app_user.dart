import 'package:flutter/foundation.dart';

import 'app_role.dart';

@immutable
class AppUser {
  const AppUser({
    required this.id,
    required this.email,
    required this.firstName,
    required this.lastName,
    required this.roles,
    this.permissions = const <String>{},
  });

  final String id;
  final String email;
  final String firstName;
  final String lastName;
  final Set<AppRole> roles;
  final Set<String> permissions;

  String get displayName => '$firstName $lastName'.trim();

  String get initials {
    final first = firstName.trim();
    final last = lastName.trim();
    final letters = [
      if (first.isNotEmpty) first[0],
      if (last.isNotEmpty) last[0],
    ].join();
    return letters.isEmpty ? '?' : letters.toUpperCase();
  }

  /// Administrator wins over doctor, which wins over patient, when an account
  /// holds more than one role.
  AppRole? get primaryRole {
    if (roles.contains(AppRole.administrator)) {
      return AppRole.administrator;
    }
    if (roles.contains(AppRole.doctor)) {
      return AppRole.doctor;
    }
    if (roles.contains(AppRole.patient)) {
      return AppRole.patient;
    }
    return null;
  }

  bool hasRole(AppRole role) => roles.contains(role);

  @override
  bool operator ==(Object other) {
    if (identical(this, other)) {
      return true;
    }
    return other is AppUser &&
        other.id == id &&
        other.email == email &&
        other.firstName == firstName &&
        other.lastName == lastName &&
        setEquals(other.roles, roles) &&
        setEquals(other.permissions, permissions);
  }

  @override
  int get hashCode => Object.hash(
    id,
    email,
    firstName,
    lastName,
    Object.hashAllUnordered(roles),
    Object.hashAllUnordered(permissions),
  );
}
