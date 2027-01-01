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

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final theme = Theme.of(context);
    final tokens = context.tokens;
    final user = ref.watch(authControllerProvider).value?.user;
    final permissions = user?.permissions.toSet() ?? <String>{};
    bool can(String permission) => permissions.contains(permission);

    final entries =
        <({String title, String description, String permission, String route})>[
          (
            title: 'Doctors',
            description: 'Add doctors and link their specialties.',
            permission: 'doctors.manage',
            route: AppRoutes.adminDoctors,
          ),
          (
            title: 'Services',
            description: 'Set durations, prices and requirements.',
            permission: 'services.manage',
            route: AppRoutes.adminServices,
          ),
          (
            title: 'Resources',
            description: 'Rooms, equipment and their capacity.',
            permission: 'resources.manage',
            route: AppRoutes.adminResources,
          ),
          (
            title: 'Working hours',
            description: 'Set when each doctor works.',
            permission: 'schedules.manage',
            route: AppRoutes.adminWorkingHours,
          ),
          (
            title: 'Bookings',
            description: 'Review and manage appointments.',
            permission: 'bookings.read',
            route: AppRoutes.adminBookings,
          ),
          (
            title: 'Schedule exceptions',
            description: 'Override a doctor’s hours for one date.',
            permission: 'schedules.manage',
            route: AppRoutes.adminScheduleExceptions,
          ),
          (
            title: 'Blocked periods',
            description: 'Block time off for a doctor.',
            permission: 'schedules.manage',
            route: AppRoutes.adminBlockedPeriods,
          ),
          (
            title: 'Holidays',
            description: 'Close the clinic on a date.',
            permission: 'holidays.manage',
            route: AppRoutes.adminHolidays,
          ),
          (
            title: 'Users',
            description: 'Manage staff and patient accounts.',
            permission: 'users.manage',
            route: AppRoutes.adminUsers,
          ),
          (
            title: 'Roles & permissions',
            description: 'Control what each role can do.',
            permission: 'roles.manage',
            route: AppRoutes.adminRoles,
          ),
          (
            title: 'Booking policy',
            description: 'Set clinic hours, notice and hold rules.',
            permission: 'booking-policies.manage',
            route: AppRoutes.adminBookingPolicy,
          ),
          (
            title: 'Reports',
            description: 'Review bookings, rates and utilisation.',
            permission: 'reports.read',
            route: AppRoutes.adminReports,
          ),
          (
            title: 'Privacy requests',
            description: 'Handle access and deletion requests.',
            permission: 'privacy.manage',
            route: AppRoutes.adminPrivacyRequests,
          ),
        ];

    final visible = [
      for (final entry in entries)
        if (can(entry.permission)) entry,
    ];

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
                final columns = constraints.maxWidth >= 600 ? 2 : 1;
                final spacing = tokens.space16;
                final cardWidth =
                    (constraints.maxWidth - spacing * (columns - 1)) / columns;
                return Wrap(
                  spacing: spacing,
                  runSpacing: spacing,
                  children: [
                    for (var index = 0; index < visible.length; index++)
                      SizedBox(
                        width: cardWidth,
                        child: _AdminMenuCard(
                          index: index + 1,
                          title: visible[index].title,
                          description: visible[index].description,
                          onTap: () => context.push(visible[index].route),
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

class _AdminMenuCard extends StatelessWidget {
  const _AdminMenuCard({
    required this.index,
    required this.title,
    required this.description,
    required this.onTap,
  });

  final int index;
  final String title;
  final String description;
  final VoidCallback onTap;

  @override
  Widget build(BuildContext context) {
    final theme = Theme.of(context);
    final tokens = context.tokens;

    return AppCard(
      onTap: onTap,
      child: Row(
        crossAxisAlignment: CrossAxisAlignment.start,
        children: [
          Text(
            index.toString().padLeft(2, '0'),
            style: theme.textTheme.labelMedium?.copyWith(
              color: theme.colorScheme.secondary.withValues(alpha: 0.85),
              letterSpacing: 0.8,
            ),
          ),
          SizedBox(width: tokens.space16),
          Expanded(
            child: Column(
              crossAxisAlignment: CrossAxisAlignment.start,
              children: [
                Text(title, style: theme.textTheme.titleLarge),
                SizedBox(height: tokens.space4),
                Text(
                  description,
                  style: theme.textTheme.bodySmall?.copyWith(
                    color: theme.colorScheme.onSurfaceVariant,
                  ),
                ),
              ],
            ),
          ),
          SizedBox(width: tokens.space8),
          Icon(
            Icons.arrow_outward,
            size: tokens.iconMedium,
            color: theme.colorScheme.onSurfaceVariant,
          ),
        ],
      ),
    );
  }
}
