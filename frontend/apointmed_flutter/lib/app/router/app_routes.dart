import '../../features/authentication/domain/app_role.dart';

abstract final class AppRoutes {
  static const String splash = '/splash';
  static const String login = '/login';
  static const String register = '/register';
  static const String forgotPassword = '/forgot-password';
  static const String resetPassword = '/reset-password';

  static const String patientHome = '/patient';
  static const String patientAccount = '/patient/account';
  static const String doctorHome = '/doctor';
  static const String doctorAccount = '/doctor/account';
  static const String adminHome = '/admin';
  static const String adminAccount = '/admin/account';

  static String homeForRole(AppRole role) {
    return switch (role) {
      AppRole.patient => patientHome,
      AppRole.doctor => doctorHome,
      AppRole.administrator => adminHome,
    };
  }

  static String accountForRole(AppRole role) {
    return switch (role) {
      AppRole.patient => patientAccount,
      AppRole.doctor => doctorAccount,
      AppRole.administrator => adminAccount,
    };
  }
}
