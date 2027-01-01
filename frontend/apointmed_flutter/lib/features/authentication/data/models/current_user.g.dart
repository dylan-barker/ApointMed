// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'current_user.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

_CurrentUser _$CurrentUserFromJson(Map<String, dynamic> json) => _CurrentUser(
  id: json['id'] as String,
  email: json['email'] as String,
  firstName: json['firstName'] as String,
  lastName: json['lastName'] as String,
  roles:
      (json['roles'] as List<dynamic>?)?.map((e) => e as String).toList() ??
      const <String>[],
  permissions:
      (json['permissions'] as List<dynamic>?)
          ?.map((e) => e as String)
          .toList() ??
      const <String>[],
  privacyConsentAtUtc: json['privacyConsentAtUtc'] == null
      ? null
      : DateTime.parse(json['privacyConsentAtUtc'] as String),
  lastLoginAtUtc: json['lastLoginAtUtc'] == null
      ? null
      : DateTime.parse(json['lastLoginAtUtc'] as String),
);

Map<String, dynamic> _$CurrentUserToJson(_CurrentUser instance) =>
    <String, dynamic>{
      'id': instance.id,
      'email': instance.email,
      'firstName': instance.firstName,
      'lastName': instance.lastName,
      'roles': instance.roles,
      'permissions': instance.permissions,
      'privacyConsentAtUtc': instance.privacyConsentAtUtc?.toIso8601String(),
      'lastLoginAtUtc': instance.lastLoginAtUtc?.toIso8601String(),
    };
