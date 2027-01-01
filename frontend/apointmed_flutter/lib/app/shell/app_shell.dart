import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';

import '../../core/constants/app_breakpoints.dart';
import '../../core/widgets/app_brand.dart';
import '../../core/widgets/app_state_widgets.dart';
import '../../features/authentication/domain/app_role.dart';
import '../../features/authentication/presentation/auth_controller.dart';
import '../../features/authentication/presentation/widgets/sign_out_dialog.dart';
import '../router/app_routes.dart';
import '../theme/app_theme.dart';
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

    if (windowSize == WindowSize.desktop) {
      return Scaffold(
        body: Column(
          children: [
            _DesktopTopNav(
              destinations: destinations,
              selectedIndex: selectedIndex,
              onSelected: onSelected,
              onSignOut: () => signOutWithConfirmation(context, ref),
            ),
            Expanded(child: child),
          ],
        ),
      );
    }

    return Scaffold(
      appBar: appBar,
      body: Row(
        children: [
          NavigationRail(
            selectedIndex: selectedIndex,
            onDestinationSelected: onSelected,
            extended: false,
            leading: Padding(
              padding: EdgeInsets.symmetric(vertical: tokens.space16),
              child: AppBrand(
                foreground: AppTheme.paperOnPine,
                showWordmark: false,
                fontSize: 22,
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

class _DesktopTopNav extends StatelessWidget {
  const _DesktopTopNav({
    required this.destinations,
    required this.selectedIndex,
    required this.onSelected,
    required this.onSignOut,
  });

  final List<ShellDestination> destinations;
  final int selectedIndex;
  final ValueChanged<int> onSelected;
  final VoidCallback onSignOut;

  @override
  Widget build(BuildContext context) {
    final theme = Theme.of(context);
    final tokens = context.tokens;

    return Material(
      color: theme.scaffoldBackgroundColor,
      child: SafeArea(
        bottom: false,
        child: Container(
          key: const Key('desktop-top-nav'),
          height: 72,
          padding: EdgeInsets.symmetric(horizontal: tokens.space32),
          decoration: BoxDecoration(
            border: Border(
              bottom: BorderSide(color: theme.colorScheme.outlineVariant),
            ),
          ),
          child: Row(
            children: [
              AppBrand(foreground: theme.colorScheme.primary, fontSize: 22),
              SizedBox(width: tokens.space32),
              Expanded(
                child: SingleChildScrollView(
                  scrollDirection: Axis.horizontal,
                  child: Row(
                    children: [
                      for (var index = 0; index < destinations.length; index++)
                        Padding(
                          padding: EdgeInsets.only(right: tokens.space4),
                          child: _TopNavLink(
                            label: destinations[index].label,
                            selected: index == selectedIndex,
                            onTap: () => onSelected(index),
                          ),
                        ),
                    ],
                  ),
                ),
              ),
              SizedBox(width: tokens.space8),
              const _ThemeModeButton(),
              SizedBox(width: tokens.space4),
              IconButton(
                onPressed: onSignOut,
                tooltip: 'Sign out',
                icon: const Icon(Icons.logout),
              ),
            ],
          ),
        ),
      ),
    );
  }
}

class _TopNavLink extends StatelessWidget {
  const _TopNavLink({
    required this.label,
    required this.selected,
    required this.onTap,
  });

  final String label;
  final bool selected;
  final VoidCallback onTap;

  @override
  Widget build(BuildContext context) {
    final theme = Theme.of(context);
    final tokens = context.tokens;

    return Semantics(
      button: true,
      selected: selected,
      child: InkWell(
        onTap: onTap,
        borderRadius: BorderRadius.circular(tokens.radiusControl),
        child: Container(
          constraints: BoxConstraints(minHeight: tokens.minTouchTarget),
          padding: EdgeInsets.symmetric(horizontal: tokens.space16),
          alignment: Alignment.center,
          decoration: BoxDecoration(
            border: Border(
              bottom: BorderSide(
                color: selected ? AppTheme.clay : Colors.transparent,
                width: 2,
              ),
            ),
          ),
          child: Text(
            label,
            style: theme.textTheme.labelLarge?.copyWith(
              color: selected
                  ? theme.colorScheme.primary
                  : theme.colorScheme.onSurfaceVariant,
            ),
          ),
        ),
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
      ThemeMode.system => Icons.contrast,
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
