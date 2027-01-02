import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';

import '../../../app/router/app_routes.dart';
import '../../../app/theme/app_tokens.dart';
import '../../../core/widgets/app_card.dart';
import '../../../core/widgets/app_responsive_frame.dart';
import '../../authentication/presentation/auth_controller.dart';

class AdminOverviewScreen extends ConsumerWidget {
  const AdminOverviewScreen({super.key});

  static const _groups = [
    _AdminGroup(
      title: 'Day to day',
      links: [
        _AdminLink(
          title: 'Bookings',
          permission: 'bookings.read',
          route: AppRoutes.adminBookings,
        ),
        _AdminLink(
          title: 'Working hours',
          permission: 'schedules.manage',
          route: AppRoutes.adminWorkingHours,
        ),
        _AdminLink(
          title: 'Schedule exceptions',
          permission: 'schedules.manage',
          route: AppRoutes.adminScheduleExceptions,
        ),
        _AdminLink(
          title: 'Blocked periods',
          permission: 'schedules.manage',
          route: AppRoutes.adminBlockedPeriods,
        ),
        _AdminLink(
          title: 'Holidays',
          permission: 'holidays.manage',
          route: AppRoutes.adminHolidays,
        ),
      ],
    ),
    _AdminGroup(
      title: 'Clinic setup',
      links: [
        _AdminLink(
          title: 'Doctors',
          permission: 'doctors.manage',
          route: AppRoutes.adminDoctors,
        ),
        _AdminLink(
          title: 'Services',
          permission: 'services.manage',
          route: AppRoutes.adminServices,
        ),
        _AdminLink(
          title: 'Resources',
          permission: 'resources.manage',
          route: AppRoutes.adminResources,
        ),
        _AdminLink(
          title: 'Booking policy',
          permission: 'booking-policies.manage',
          route: AppRoutes.adminBookingPolicy,
        ),
      ],
    ),
    _AdminGroup(
      title: 'People and records',
      links: [
        _AdminLink(
          title: 'Users',
          permission: 'users.manage',
          route: AppRoutes.adminUsers,
        ),
        _AdminLink(
          title: 'Roles & permissions',
          permission: 'roles.manage',
          route: AppRoutes.adminRoles,
        ),
        _AdminLink(
          title: 'Privacy requests',
          permission: 'privacy.manage',
          route: AppRoutes.adminPrivacyRequests,
        ),
        _AdminLink(
          title: 'Reports',
          permission: 'reports.read',
          route: AppRoutes.adminReports,
        ),
      ],
    ),
  ];

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final theme = Theme.of(context);
    final tokens = context.tokens;
    final user = ref.watch(authControllerProvider).value?.user;
    final permissions = user?.permissions.toSet() ?? <String>{};
    bool can(String permission) => permissions.contains(permission);

    final visibleGroups = <_AdminGroup>[];
    for (final group in _groups) {
      final links = [
        for (final link in group.links)
          if (can(link.permission)) link,
      ];
      if (links.isNotEmpty) {
        visibleGroups.add(_AdminGroup(title: group.title, links: links));
      }
    }

    return SingleChildScrollView(
      child: AppResponsiveFrame(
        child: Column(
          crossAxisAlignment: CrossAxisAlignment.stretch,
          children: [
            SizedBox(height: tokens.space24),
            Text('Clinic overview', style: theme.textTheme.headlineLarge),
            SizedBox(height: tokens.space8),
            Text(
              'Signed in as ${user?.displayName ?? 'administrator'}',
              style: theme.textTheme.bodyMedium?.copyWith(
                color: theme.colorScheme.onSurfaceVariant,
              ),
            ),
            SizedBox(height: tokens.space24),
            LayoutBuilder(
              builder: (context, constraints) {
                final columns = constraints.maxWidth >= 1024
                    ? 3
                    : constraints.maxWidth >= 600
                    ? 2
                    : 1;
                final spacing = tokens.space16;
                final panelWidth =
                    (constraints.maxWidth - spacing * (columns - 1)) / columns;
                return Wrap(
                  spacing: spacing,
                  runSpacing: spacing,
                  children: [
                    for (final group in visibleGroups)
                      SizedBox(
                        width: panelWidth,
                        child: _AdminGroupPanel(
                          group: group,
                          onOpen: (route) => context.push(route),
                        ),
                      ),
                  ],
                );
              },
            ),
            SizedBox(height: tokens.space32),
          ],
        ),
      ),
    );
  }
}

class _AdminGroup {
  const _AdminGroup({required this.title, required this.links});

  final String title;
  final List<_AdminLink> links;
}

class _AdminLink {
  const _AdminLink({
    required this.title,
    required this.permission,
    required this.route,
  });

  final String title;
  final String permission;
  final String route;
}

class _AdminGroupPanel extends StatelessWidget {
  const _AdminGroupPanel({required this.group, required this.onOpen});

  final _AdminGroup group;
  final ValueChanged<String> onOpen;

  @override
  Widget build(BuildContext context) {
    final theme = Theme.of(context);
    final tokens = context.tokens;

    return AppCard(
      padding: EdgeInsets.zero,
      child: Material(
        type: MaterialType.transparency,
        child: Column(
          crossAxisAlignment: CrossAxisAlignment.stretch,
          children: [
            Padding(
              padding: EdgeInsets.all(tokens.space16),
              child: Text(group.title, style: theme.textTheme.titleLarge),
            ),
            for (final link in group.links) ...[
              const Divider(height: 1),
              ListTile(
                contentPadding: EdgeInsets.symmetric(
                  horizontal: tokens.space16,
                ),
                title: Text(link.title, style: theme.textTheme.titleMedium),
                onTap: () => onOpen(link.route),
              ),
            ],
          ],
        ),
      ),
    );
  }
}
