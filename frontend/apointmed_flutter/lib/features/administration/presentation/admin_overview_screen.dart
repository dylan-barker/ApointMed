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

    return SingleChildScrollView(
      child: AppResponsiveFrame(
        child: Column(
          crossAxisAlignment: CrossAxisAlignment.stretch,
          children: [
            SizedBox(height: tokens.space24),
            Text('Clinic overview', style: theme.textTheme.headlineMedium),
            SizedBox(height: tokens.space8),
            Text(
              'Signed in as ${user?.displayName ?? 'administrator'}',
              style: theme.textTheme.bodyMedium?.copyWith(
                color: theme.colorScheme.onSurfaceVariant,
              ),
            ),
            SizedBox(height: tokens.space24),
            Wrap(
              spacing: tokens.space16,
              runSpacing: tokens.space16,
              children: [
                if (can('doctors.manage'))
                  _AdminMenuCard(
                    title: 'Doctors',
                    description: 'Add doctors and link their specialties.',
                    icon: Icons.medical_services_outlined,
                    onTap: () => context.push(AppRoutes.adminDoctors),
                  ),
                if (can('services.manage'))
                  _AdminMenuCard(
                    title: 'Services',
                    description: 'Set durations, prices and requirements.',
                    icon: Icons.list_alt_outlined,
                    onTap: () => context.push(AppRoutes.adminServices),
                  ),
                if (can('resources.manage'))
                  _AdminMenuCard(
                    title: 'Resources',
                    description: 'Rooms, equipment and their capacity.',
                    icon: Icons.meeting_room_outlined,
                    onTap: () => context.push(AppRoutes.adminResources),
                  ),
                if (can('schedules.manage'))
                  _AdminMenuCard(
                    title: 'Working hours',
                    description: 'Set when each doctor works.',
                    icon: Icons.schedule_outlined,
                    onTap: () => context.push(AppRoutes.adminWorkingHours),
                  ),
                if (can('bookings.read'))
                  _AdminMenuCard(
                    title: 'Bookings',
                    description: 'Review and manage appointments.',
                    icon: Icons.event_note_outlined,
                    onTap: () => context.push(AppRoutes.adminBookings),
                  ),
                if (can('schedules.manage'))
                  _AdminMenuCard(
                    title: 'Schedule exceptions',
                    description: 'Override a doctor’s hours for one date.',
                    icon: Icons.event_available_outlined,
                    onTap: () =>
                        context.push(AppRoutes.adminScheduleExceptions),
                  ),
                if (can('schedules.manage'))
                  _AdminMenuCard(
                    title: 'Blocked periods',
                    description: 'Block time off for a doctor.',
                    icon: Icons.block_outlined,
                    onTap: () => context.push(AppRoutes.adminBlockedPeriods),
                  ),
                if (can('holidays.manage'))
                  _AdminMenuCard(
                    title: 'Holidays',
                    description: 'Close the clinic on a date.',
                    icon: Icons.event_busy_outlined,
                    onTap: () => context.push(AppRoutes.adminHolidays),
                  ),
                if (can('users.manage'))
                  _AdminMenuCard(
                    title: 'Users',
                    description: 'Manage staff and patient accounts.',
                    icon: Icons.people_outline,
                    onTap: () => context.push(AppRoutes.adminUsers),
                  ),
                if (can('roles.manage'))
                  _AdminMenuCard(
                    title: 'Roles & permissions',
                    description: 'Control what each role can do.',
                    icon: Icons.admin_panel_settings_outlined,
                    onTap: () => context.push(AppRoutes.adminRoles),
                  ),
                if (can('booking-policies.manage'))
                  _AdminMenuCard(
                    title: 'Booking policy',
                    description: 'Set clinic hours, notice and hold rules.',
                    icon: Icons.tune_outlined,
                    onTap: () => context.push(AppRoutes.adminBookingPolicy),
                  ),
                if (can('reports.read'))
                  _AdminMenuCard(
                    title: 'Reports',
                    description: 'Review bookings, rates and utilisation.',
                    icon: Icons.bar_chart_outlined,
                    onTap: () => context.push(AppRoutes.adminReports),
                  ),
              ],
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
    required this.title,
    required this.description,
    required this.icon,
    required this.onTap,
  });

  final String title;
  final String description;
  final IconData icon;
  final VoidCallback onTap;

  @override
  Widget build(BuildContext context) {
    final theme = Theme.of(context);
    final tokens = context.tokens;
    final width = MediaQuery.sizeOf(context).width;
    return SizedBox(
      width: width >= 600 ? 320 : double.infinity,
      child: AppCard(
        onTap: onTap,
        child: Row(
          children: [
            Icon(
              icon,
              color: theme.colorScheme.primary,
              size: tokens.iconLarge,
            ),
            SizedBox(width: tokens.space16),
            Expanded(
              child: Column(
                crossAxisAlignment: CrossAxisAlignment.start,
                children: [
                  Text(title, style: theme.textTheme.titleMedium),
                  SizedBox(height: tokens.space4),
                  Text(description, style: theme.textTheme.bodySmall),
                ],
              ),
            ),
            Icon(
              Icons.chevron_right,
              color: theme.colorScheme.onSurfaceVariant,
            ),
          ],
        ),
      ),
    );
  }
}
