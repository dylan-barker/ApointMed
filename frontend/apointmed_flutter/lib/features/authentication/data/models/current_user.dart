import 'package:freezed_annotation/freezed_annotation.dart';

part 'current_user.freezed.dart';
part 'current_user.g.dart';

@freezed
abstract class CurrentUser with _$CurrentUser {
  const factory CurrentUser({
    required String id,
    required String email,
    required String firstName,
    required String lastName,
    @Default(<String>[]) List<String> roles,
    @Default(<String>[]) List<String> permissions,
    DateTime? privacyConsentAtUtc,
    DateTime? lastLoginAtUtc,
  }) = _CurrentUser;

  factory CurrentUser.fromJson(Map<String, dynamic> json) =>
      _$CurrentUserFromJson(json);
}
