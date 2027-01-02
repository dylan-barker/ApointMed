import '../../features/authentication/domain/app_role.dart';

abstract final class AppRoutes {
  static const String splash = '/splash';
  static const String login = '/login';
  static const String register = '/register';
  static const String forgotPassword = '/forgot-password';
  static const String resetPassword = '/reset-password';
  static const String privacy = '/privacy';
  static const String privacyNotice = '/privacy-notice';

  static const String patientHome = '/patient';
  static const String patientAppointments = '/patient/appointments';
  static const String patientProfile = '/patient/profile';
  static const String patientBook = '/patient/book';
  static const String doctorHome = '/doctor';
  static const String doctorAccount = '/doctor/account';
  static const String adminHome = '/admin';
  static const String adminAccount = '/admin/account';
  static const String adminDoctors = '/admin/doctors';
  static const String adminServices = '/admin/services';
  static const String adminResources = '/admin/resources';
  static const String adminWorkingHours = '/admin/working-hours';
  static const String adminBookings = '/admin/bookings';
  static const String adminUsers = '/admin/users';
  static const String adminRoles = '/admin/roles';
  static const String adminBookingPolicy = '/admin/booking-policy';
  static const String adminHolidays = '/admin/holidays';
  static const String adminBlockedPeriods = '/admin/blocked-periods';
  static const String adminScheduleExceptions = '/admin/schedule-exceptions';
  static const String adminReports = '/admin/reports';
  static const String adminPrivacyRequests = '/admin/privacy-requests';

  static String patientAppointment(String id) => '/patient/appointments/$id';

  static String patientReschedule(String id) =>
      '/patient/appointments/$id/reschedule';

  static String homeForRole(AppRole role) {
    return switch (role) {
      AppRole.patient => patientHome,
      AppRole.doctor => doctorHome,
      AppRole.administrator => adminHome,
    };
  }

  static String accountForRole(AppRole role) {
    return switch (role) {
      AppRole.patient => patientProfile,
      AppRole.doctor => doctorAccount,
      AppRole.administrator => adminAccount,
    };
  }
}
