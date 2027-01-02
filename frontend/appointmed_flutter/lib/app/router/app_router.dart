import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';

import '../../core/widgets/app_state_widgets.dart';
import '../../features/administration/presentation/admin_bookings_screen.dart';
import '../../features/administration/presentation/admin_blocked_periods_screen.dart';
import '../../features/administration/presentation/admin_booking_policy_screen.dart';
import '../../features/administration/presentation/admin_doctors_screen.dart';
import '../../features/administration/presentation/admin_holidays_screen.dart';
import '../../features/administration/presentation/admin_overview_screen.dart';
import '../../features/administration/presentation/admin_resources_screen.dart';
import '../../features/administration/presentation/admin_reports_screen.dart';
import '../../features/administration/presentation/admin_roles_screen.dart';
import '../../features/administration/presentation/admin_schedule_exceptions_screen.dart';
import '../../features/administration/presentation/admin_services_screen.dart';
import '../../features/administration/presentation/admin_users_screen.dart';
import '../../features/administration/presentation/admin_working_hours_screen.dart';
import '../../features/authentication/presentation/auth_controller.dart';
import '../../features/authentication/presentation/auth_state.dart';
import '../../features/authentication/presentation/screens/account_screen.dart';
import '../../features/authentication/presentation/screens/forgot_password_screen.dart';
import '../../features/authentication/presentation/screens/login_screen.dart';
import '../../features/authentication/presentation/screens/register_screen.dart';
import '../../features/authentication/presentation/screens/reset_password_screen.dart';
import '../../features/authentication/presentation/screens/splash_screen.dart';
import '../../features/bookings/presentation/doctor_schedule_screen.dart';
import '../../features/bookings/presentation/booking_detail_screen.dart';
import '../../features/bookings/presentation/booking_flow_screen.dart';
import '../../features/bookings/presentation/patient_appointments_screen.dart';
import '../../features/bookings/presentation/patient_home_screen.dart';
import '../../features/bookings/presentation/reschedule_booking_screen.dart';
import '../../features/customers/presentation/patient_profile_screen.dart';
import '../../features/privacy/presentation/privacy_notice_screen.dart';
import '../../features/privacy/presentation/privacy_requests_screen.dart';
import '../../features/privacy/presentation/admin_privacy_requests_screen.dart';
import '../shell/app_shell.dart';
import 'app_routes.dart';
import 'auth_redirect.dart';

final routerProvider = Provider<GoRouter>((ref) {
  final notifier = AuthRouterNotifier(ref);
  ref.onDispose(notifier.dispose);

  return GoRouter(
    initialLocation: AppRoutes.splash,
    refreshListenable: notifier,
    redirect: (context, state) {
      return resolveAuthRedirect(
        auth: ref.read(authControllerProvider),
        uri: state.uri,
      );
    },
    routes: [
      GoRoute(
        path: AppRoutes.splash,
        builder: (context, state) => const SplashScreen(),
      ),
      GoRoute(
        path: AppRoutes.login,
        builder: (context, state) => const LoginScreen(),
      ),
      GoRoute(
        path: AppRoutes.register,
        builder: (context, state) => const RegisterScreen(),
      ),
      GoRoute(
        path: AppRoutes.forgotPassword,
        builder: (context, state) => const ForgotPasswordScreen(),
      ),
      GoRoute(
        path: AppRoutes.resetPassword,
        builder: (context, state) => ResetPasswordScreen(
          email: state.uri.queryParameters['email'],
          token: state.uri.queryParameters['token'],
        ),
      ),
      GoRoute(
        path: AppRoutes.privacyNotice,
        builder: (context, state) => const PrivacyNoticeScreen(),
      ),
      GoRoute(
        path: AppRoutes.privacy,
        builder: (context, state) => const PrivacyRequestsScreen(),
      ),
      GoRoute(
        path: AppRoutes.patientBook,
        builder: (context, state) => const BookingFlowScreen(),
      ),
      GoRoute(
        path: '/patient/appointments/:id',
        builder: (context, state) =>
            BookingDetailScreen(bookingId: state.pathParameters['id']!),
      ),
      GoRoute(
        path: '/patient/appointments/:id/reschedule',
        builder: (context, state) =>
            RescheduleBookingScreen(bookingId: state.pathParameters['id']!),
      ),
      GoRoute(
        path: AppRoutes.adminDoctors,
        builder: (context, state) => const AdminDoctorsScreen(),
      ),
      GoRoute(
        path: AppRoutes.adminServices,
        builder: (context, state) => const AdminServicesScreen(),
      ),
      GoRoute(
        path: AppRoutes.adminResources,
        builder: (context, state) => const AdminResourcesScreen(),
      ),
      GoRoute(
        path: AppRoutes.adminWorkingHours,
        builder: (context, state) => const AdminWorkingHoursScreen(),
      ),
      GoRoute(
        path: AppRoutes.adminBookings,
        builder: (context, state) => const AdminBookingsScreen(),
      ),
      GoRoute(
        path: AppRoutes.adminUsers,
        builder: (context, state) => const AdminUsersScreen(),
      ),
      GoRoute(
        path: AppRoutes.adminRoles,
        builder: (context, state) => const AdminRolesScreen(),
      ),
      GoRoute(
        path: AppRoutes.adminBookingPolicy,
        builder: (context, state) => const AdminBookingPolicyScreen(),
      ),
      GoRoute(
        path: AppRoutes.adminHolidays,
        builder: (context, state) => const AdminHolidaysScreen(),
      ),
      GoRoute(
        path: AppRoutes.adminBlockedPeriods,
        builder: (context, state) => const AdminBlockedPeriodsScreen(),
      ),
      GoRoute(
        path: AppRoutes.adminScheduleExceptions,
        builder: (context, state) => const AdminScheduleExceptionsScreen(),
      ),
      GoRoute(
        path: AppRoutes.adminReports,
        builder: (context, state) => const AdminReportsScreen(),
      ),
      GoRoute(
        path: AppRoutes.adminPrivacyRequests,
        builder: (context, state) => const AdminPrivacyRequestsScreen(),
      ),
      ShellRoute(
        builder: (context, state, child) =>
            AppShell(location: state.uri.path, child: child),
        routes: [
          GoRoute(
            path: AppRoutes.patientHome,
            builder: (context, state) => const PatientHomeScreen(),
            routes: [
              GoRoute(
                path: 'appointments',
                builder: (context, state) => const PatientAppointmentsScreen(),
              ),
              GoRoute(
                path: 'profile',
                builder: (context, state) => const PatientProfileScreen(),
              ),
            ],
          ),
          GoRoute(
            path: AppRoutes.doctorHome,
            builder: (context, state) => const DoctorScheduleScreen(),
            routes: [
              GoRoute(
                path: 'account',
                builder: (context, state) => const AccountScreen(),
              ),
            ],
          ),
          GoRoute(
            path: AppRoutes.adminHome,
            builder: (context, state) => const AdminOverviewScreen(),
            routes: [
              GoRoute(
                path: 'account',
                builder: (context, state) => const AccountScreen(),
              ),
            ],
          ),
        ],
      ),
    ],
    errorBuilder: (context, state) => Scaffold(
      body: AppErrorState(
        title: 'Page not found',
        message: "We couldn't find that screen.",
        retryLabel: 'Go to home',
        onRetry: () => context.go('/'),
      ),
    ),
  );
});

class AuthRouterNotifier extends ChangeNotifier {
  AuthRouterNotifier(Ref ref) {
    _subscription = ref.listen<AsyncValue<AuthState>>(authControllerProvider, (
      previous,
      next,
    ) {
      if (previous != next) {
        notifyListeners();
      }
    });
  }

  ProviderSubscription<AsyncValue<AuthState>>? _subscription;

  @override
  void dispose() {
    _subscription?.close();
    _subscription = null;
    super.dispose();
  }
}
