import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';

import '../../core/widgets/app_state_widgets.dart';
import '../../features/administration/presentation/admin_overview_screen.dart';
import '../../features/authentication/presentation/auth_controller.dart';
import '../../features/authentication/presentation/auth_state.dart';
import '../../features/authentication/presentation/screens/account_screen.dart';
import '../../features/authentication/presentation/screens/forgot_password_screen.dart';
import '../../features/authentication/presentation/screens/login_screen.dart';
import '../../features/authentication/presentation/screens/register_screen.dart';
import '../../features/authentication/presentation/screens/reset_password_screen.dart';
import '../../features/authentication/presentation/screens/splash_screen.dart';
import '../../features/bookings/presentation/doctor_schedule_screen.dart';
import '../../features/bookings/presentation/patient_home_screen.dart';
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
      ShellRoute(
        builder: (context, state, child) =>
            AppShell(location: state.uri.path, child: child),
        routes: [
          GoRoute(
            path: AppRoutes.patientHome,
            builder: (context, state) => const PatientHomeScreen(),
            routes: [
              GoRoute(
                path: 'account',
                builder: (context, state) => const AccountScreen(),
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
