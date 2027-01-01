import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';

import '../../core/constants/app_breakpoints.dart';
import '../../core/widgets/app_state_widgets.dart';
import '../../features/authentication/domain/app_role.dart';
import '../../features/authentication/presentation/auth_controller.dart';
import '../../features/authentication/presentation/widgets/sign_out_dialog.dart';
import '../router/app_routes.dart';
import '../theme/app_tokens.dart';
import '../theme/theme_mode_controller.dart';

class ShellDestination {
  const ShellDestination({
    required this.path,
    required this.label,
    required this.icon,
    required this.selectedIcon,
  });

  final String path;
  final String label;
  final IconData icon;
  final IconData selectedIcon;
}

List<ShellDestination> destinationsForRole(AppRole role) {
  return switch (role) {
    AppRole.patient => const [
      ShellDestination(
        path: AppRoutes.patientHome,
        label: 'Home',
        icon: Icons.home_outlined,
        selectedIcon: Icons.home,
      ),
      ShellDestination(
        path: AppRoutes.patientAppointments,
        label: 'Appointments',
        icon: Icons.event_note_outlined,
        selectedIcon: Icons.event_note,
      ),
      ShellDestination(
        path: AppRoutes.patientProfile,
        label: 'Profile',
        icon: Icons.person_outline,
        selectedIcon: Icons.person,
      ),
    ],
    AppRole.doctor => const [
      ShellDestination(
        path: AppRoutes.doctorHome,
        label: 'Schedule',
        icon: Icons.calendar_today_outlined,
        selectedIcon: Icons.calendar_today,
      ),
      ShellDestination(
        path: AppRoutes.doctorAccount,
        label: 'Account',
        icon: Icons.person_outline,
        selectedIcon: Icons.person,
      ),
    ],
    AppRole.administrator => const [
      ShellDestination(
        path: AppRoutes.adminHome,
        label: 'Overview',
        icon: Icons.dashboard_outlined,
        selectedIcon: Icons.dashboard,
      ),
      ShellDestination(
        path: AppRoutes.adminAccount,
        label: 'Account',
        icon: Icons.person_outline,
        selectedIcon: Icons.person,
      ),
    ],
  };
}

int selectedDestinationIndex(
  String location,
  List<ShellDestination> destinations,
) {
  int? bestIndex;
  for (var index = 0; index < destinations.length; index++) {
    final path = destinations[index].path;
    final matches = location == path || location.startsWith('$path/');
    if (!matches) {
      continue;
    }
    if (bestIndex == null ||
        path.length > destinations[bestIndex].path.length) {
      bestIndex = index;
    }
  }
  return bestIndex ?? 0;
}

class AppShell extends ConsumerWidget {
  const AppShell({super.key, required this.location, required this.child});

  final String location;
  final Widget child;

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final theme = Theme.of(context);
    final tokens = context.tokens;
    final user = ref.watch(authControllerProvider).value?.user;

    if (user == null) {
      return const Scaffold(body: AppLoadingIndicator());
    }

    final role = user.primaryRole ?? AppRole.patient;
    final destinations = destinationsForRole(role);
    final selectedIndex = selectedDestinationIndex(location, destinations);
    final current = destinations[selectedIndex];
    final windowSize = WindowSize.of(context);

    final appBar = AppBar(
      title: Text(current.label),
      actions: [
        const _ThemeModeButton(),
        IconButton(
          onPressed: () => signOutWithConfirmation(context, ref),
          tooltip: 'Sign out',
          icon: const Icon(Icons.logout),
        ),
      ],
    );

    void onSelected(int index) => context.go(destinations[index].path);

    if (windowSize == WindowSize.mobile) {
      return Scaffold(
        appBar: appBar,
        body: child,
        bottomNavigationBar: NavigationBar(
          selectedIndex: selectedIndex,
          onDestinationSelected: onSelected,
          destinations: [
            for (final destination in destinations)
              NavigationDestination(
                icon: Icon(destination.icon),
                selectedIcon: Icon(destination.selectedIcon),
                label: destination.label,
              ),
          ],
        ),
      );
    }

    final isDesktop = windowSize == WindowSize.desktop;

    return Scaffold(
      appBar: appBar,
      body: Row(
        children: [
          NavigationRail(
            selectedIndex: selectedIndex,
            onDestinationSelected: onSelected,
            extended: isDesktop,
            minExtendedWidth: 240,
            labelType: isDesktop
                ? NavigationRailLabelType.none
                : NavigationRailLabelType.none,
            leading: Padding(
              padding: EdgeInsets.symmetric(
                vertical: tokens.space16,
                horizontal: isDesktop ? tokens.space16 : 0,
              ),
              child: isDesktop
                  ? Row(
                      mainAxisSize: MainAxisSize.min,
                      children: [
                        Icon(
                          Icons.medical_services_outlined,
                          color: theme.colorScheme.primary,
                          size: tokens.iconRegular,
                        ),
                        SizedBox(width: tokens.space8),
                        Text(
                          'ApointMed',
                          style: theme.textTheme.titleLarge?.copyWith(
                            color: theme.colorScheme.primary,
                          ),
                        ),
                      ],
                    )
                  : Icon(
                      Icons.medical_services_outlined,
                      color: theme.colorScheme.primary,
                      size: tokens.iconRegular,
                    ),
            ),
            destinations: [
              for (final destination in destinations)
                NavigationRailDestination(
                  icon: Tooltip(
                    message: destination.label,
                    child: Icon(destination.icon),
                  ),
                  selectedIcon: Tooltip(
                    message: destination.label,
                    child: Icon(destination.selectedIcon),
                  ),
                  label: Text(destination.label),
                ),
            ],
          ),
          const VerticalDivider(width: 1),
          Expanded(child: child),
        ],
      ),
    );
  }
}

class _ThemeModeButton extends ConsumerWidget {
  const _ThemeModeButton();

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final mode = ref.watch(themeModeProvider);
    final icon = switch (mode) {
      ThemeMode.system => Icons.brightness_auto_outlined,
      ThemeMode.light => Icons.light_mode_outlined,
      ThemeMode.dark => Icons.dark_mode_outlined,
    };

    return PopupMenuButton<ThemeMode>(
      tooltip: 'Theme',
      icon: Icon(icon),
      initialValue: mode,
      onSelected: (selected) {
        ref.read(themeModeProvider.notifier).setMode(selected);
      },
      itemBuilder: (context) => [
        CheckedPopupMenuItem(
          value: ThemeMode.system,
          checked: mode == ThemeMode.system,
          child: const Text('System theme'),
        ),
        CheckedPopupMenuItem(
          value: ThemeMode.light,
          checked: mode == ThemeMode.light,
          child: const Text('Light'),
        ),
        CheckedPopupMenuItem(
          value: ThemeMode.dark,
          checked: mode == ThemeMode.dark,
          child: const Text('Dark'),
        ),
      ],
    );
  }
}
