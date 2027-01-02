import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';

import '../../../app/router/app_routes.dart';
import '../../../app/theme/app_tokens.dart';
import '../../../core/constants/app_breakpoints.dart';
import '../../../core/errors/api_exception.dart';
import '../../../core/utils/clinic_time.dart';
import '../../../core/widgets/app_button.dart';
import '../../../core/widgets/app_card.dart';
import '../../../core/widgets/app_responsive_frame.dart';
import '../../../core/widgets/app_state_widgets.dart';
import '../../authentication/presentation/auth_controller.dart';
import '../../clinic/data/clinic_directory_provider.dart';
import '../../clinic/data/clinic_providers.dart';
import '../../clinic/domain/clinic_directory.dart';
import '../data/booking_providers.dart';
import '../domain/booking.dart';
import 'widgets/status_badge.dart';

class PatientHomeScreen extends ConsumerWidget {
  const PatientHomeScreen({super.key});

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final theme = Theme.of(context);
    final tokens = context.tokens;
    final user = ref.watch(authControllerProvider).value?.user;
    final bookings = ref.watch(patientUpcomingBookingsProvider);
    final timeZone = ref.watch(clinicTimeZoneProvider);
    final directory = ref.watch(clinicDirectoryProvider);

    if (timeZone.hasError || bookings.hasError || directory.hasError) {
      final error = bookings.error ?? timeZone.error ?? directory.error;
      return AppErrorState(
        message: error is ApiException
            ? error.message
            : "We couldn't load your appointments. Try again.",
        onRetry: () {
          ref.invalidate(patientUpcomingBookingsProvider);
          ref.invalidate(clinicTimeZoneProvider);
          ref.invalidate(clinicDirectoryProvider);
        },
      );
    }
    if (!bookings.hasValue || !timeZone.hasValue || !directory.hasValue) {
      return const AppLoadingIndicator(label: 'Loading appointments');
    }
    final upcoming = bookings.requireValue.take(4).toList(growable: false);
    final timeZoneId = timeZone.requireValue;
    final directoryValue = directory.requireValue;
    final mobile = WindowSize.of(context) == WindowSize.mobile;

    final greeting = Text(
      'Hello, ${user?.firstName ?? 'there'}',
      style: theme.textTheme.headlineLarge,
    );
    final bookButton = AppButton(
      label: 'Book appointment',
      icon: Icons.add,
      onPressed: () => context.push(AppRoutes.patientBook),
      expand: mobile,
    );

    return SingleChildScrollView(
      child: AppResponsiveFrame(
        child: Column(
          crossAxisAlignment: CrossAxisAlignment.stretch,
          children: [
            SizedBox(height: tokens.space24),
            if (mobile) ...[
              greeting,
              SizedBox(height: tokens.space16),
              bookButton,
            ] else
              Row(
                children: [
                  Expanded(child: greeting),
                  SizedBox(width: tokens.space24),
                  bookButton,
                ],
              ),
            SizedBox(height: tokens.space24),
            _UpcomingAppointmentsPanel(
              bookings: upcoming,
              timeZoneId: timeZoneId,
              directory: directoryValue,
              onOpen: (booking) =>
                  context.push(AppRoutes.patientAppointment(booking.id)),
            ),
            SizedBox(height: tokens.space32),
          ],
        ),
      ),
    );
  }
}

class _UpcomingAppointmentsPanel extends StatelessWidget {
  const _UpcomingAppointmentsPanel({
    required this.bookings,
    required this.timeZoneId,
    required this.directory,
    required this.onOpen,
  });

  final List<Booking> bookings;
  final String timeZoneId;
  final ClinicDirectory directory;
  final ValueChanged<Booking> onOpen;

  @override
  Widget build(BuildContext context) {
    final theme = Theme.of(context);
    final tokens = context.tokens;
    final groups = <String, List<Booking>>{};
    for (final booking in bookings) {
      final local = ClinicTime.fromUtc(booking.startDateTimeUtc, timeZoneId);
      groups.putIfAbsent(ClinicTime.dateKey(local), () => []).add(booking);
    }

    return AppCard(
      padding: EdgeInsets.zero,
      child: Material(
        type: MaterialType.transparency,
        child: Column(
          crossAxisAlignment: CrossAxisAlignment.stretch,
          children: [
            Padding(
              padding: EdgeInsets.fromLTRB(
                tokens.space16,
                tokens.space16,
                tokens.space16,
                tokens.space8,
              ),
              child: Text(
                'Upcoming appointments',
                style: theme.textTheme.titleLarge,
              ),
            ),
            if (bookings.isEmpty)
              Padding(
                padding: EdgeInsets.fromLTRB(
                  tokens.space16,
                  0,
                  tokens.space16,
                  tokens.space16,
                ),
                child: Column(
                  crossAxisAlignment: CrossAxisAlignment.start,
                  children: [
                    Text(
                      'You have no upcoming appointments',
                      style: theme.textTheme.titleMedium,
                    ),
                    SizedBox(height: tokens.space4),
                    Text(
                      'When you request an appointment, it will appear here '
                      'with its current status.',
                      style: theme.textTheme.bodyMedium?.copyWith(
                        color: theme.colorScheme.onSurfaceVariant,
                      ),
                    ),
                  ],
                ),
              )
            else
              for (final group in groups.entries) ...[
                const Divider(height: 1),
                Padding(
                  padding: EdgeInsets.fromLTRB(
                    tokens.space16,
                    tokens.space16,
                    tokens.space16,
                    tokens.space4,
                  ),
                  child: Text(
                    ClinicTime.longDate(
                      ClinicTime.fromUtc(
                        group.value.first.startDateTimeUtc,
                        timeZoneId,
                      ),
                    ),
                    style: theme.textTheme.labelLarge?.copyWith(
                      color: theme.colorScheme.onSurfaceVariant,
                    ),
                  ),
                ),
                for (var index = 0; index < group.value.length; index++) ...[
                  if (index > 0)
                    Divider(
                      height: 1,
                      indent: tokens.space16,
                      endIndent: tokens.space16,
                    ),
                  _UpcomingAppointmentRow(
                    booking: group.value[index],
                    timeZoneId: timeZoneId,
                    doctorName: directory.doctorName(
                      group.value[index].doctorId,
                    ),
                    serviceName: directory.serviceName(
                      group.value[index].serviceId,
                    ),
                    onTap: () => onOpen(group.value[index]),
                  ),
                ],
              ],
          ],
        ),
      ),
    );
  }
}

class _UpcomingAppointmentRow extends StatelessWidget {
  const _UpcomingAppointmentRow({
    required this.booking,
    required this.timeZoneId,
    required this.doctorName,
    required this.serviceName,
    required this.onTap,
  });

  final Booking booking;
  final String timeZoneId;
  final String doctorName;
  final String serviceName;
  final VoidCallback onTap;

  @override
  Widget build(BuildContext context) {
    final theme = Theme.of(context);
    final tokens = context.tokens;
    final local = ClinicTime.fromUtc(booking.startDateTimeUtc, timeZoneId);

    return ListTile(
      onTap: onTap,
      titleAlignment: ListTileTitleAlignment.top,
      contentPadding: EdgeInsets.symmetric(
        horizontal: tokens.space16,
        vertical: tokens.space4,
      ),
      horizontalTitleGap: tokens.space12,
      leading: Text(
        ClinicTime.time(local),
        style: theme.textTheme.titleLarge?.copyWith(
          fontFeatures: const [FontFeature.tabularFigures()],
        ),
      ),
      title: Text(doctorName, style: theme.textTheme.titleMedium),
      subtitle: Padding(
        padding: EdgeInsets.only(top: tokens.space4),
        child: Column(
          crossAxisAlignment: CrossAxisAlignment.start,
          children: [
            Text(
              serviceName,
              style: theme.textTheme.bodySmall?.copyWith(
                color: theme.colorScheme.onSurfaceVariant,
              ),
            ),
            SizedBox(height: tokens.space8),
            BookingStatusBadge(booking: booking),
            if (booking.isExpired) ...[
              SizedBox(height: tokens.space8),
              Text(
                'The request expired before it was confirmed.',
                style: theme.textTheme.bodySmall,
              ),
            ],
          ],
        ),
      ),
    );
  }
}
