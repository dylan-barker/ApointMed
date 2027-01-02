import '../domain/app_role.dart';
import '../domain/app_user.dart';
import 'models/auth_response.dart';
import 'models/current_user.dart';

abstract final class AuthMapper {
  static AppUser fromAuthUser(AuthUserDto dto) {
    return AppUser(
      id: dto.id,
      email: dto.email,
      firstName: dto.firstName,
      lastName: dto.lastName,
      roles: _parseRoles(dto.roles),
    );
  }

  static AppUser fromCurrentUser(CurrentUser dto) {
    return AppUser(
      id: dto.id,
      email: dto.email,
      firstName: dto.firstName,
      lastName: dto.lastName,
      roles: _parseRoles(dto.roles),
      permissions: dto.permissions.toSet(),
    );
  }

  static Set<AppRole> _parseRoles(List<String> values) {
    final roles = <AppRole>{};
    for (final value in values) {
      final role = AppRole.tryParse(value);
      if (role != null) {
        roles.add(role);
      }
    }
    return roles;
  }
}
