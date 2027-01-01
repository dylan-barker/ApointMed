import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';

import '../../../app/router/app_routes.dart';
import '../../../app/theme/app_theme.dart';
import '../../../app/theme/app_tokens.dart';
import '../../../core/errors/api_exception.dart';
import '../../../core/utils/clinic_time.dart';
import '../../../core/widgets/app_card.dart';
import '../../../core/widgets/app_button.dart';
import '../../../core/widgets/app_responsive_frame.dart';
import '../../../core/widgets/app_state_widgets.dart';
import '../../authentication/presentation/auth_controller.dart';
import '../../clinic/data/clinic_directory_provider.dart';
import '../../clinic/data/clinic_providers.dart';
import '../../clinic/domain/clinic_directory.dart';
import '../data/booking_providers.dart';
import '../domain/booking.dart';
import 'widgets/appointment_card.dart';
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
    final upcoming = bookings.requireValue;
    final timeZoneId = timeZone.requireValue;
    final directoryValue = directory.requireValue;
    final next = upcoming.isEmpty ? null : upcoming.first;
    final later = upcoming.skip(1).take(3).toList();

    return SingleChildScrollView(
      child: AppResponsiveFrame(
        child: Column(
          crossAxisAlignment: CrossAxisAlignment.stretch,
          children: [
            SizedBox(height: tokens.space24),
            Text(
              'Hello, ${user?.firstName ?? 'there'}',
              style: theme.textTheme.headlineLarge,
            ),
            SizedBox(height: tokens.space24),
            LayoutBuilder(
              builder: (context, constraints) {
                final wide = constraints.maxWidth >= 600;
                final main = Column(
                  crossAxisAlignment: CrossAxisAlignment.stretch,
                  children: [
                    _NextAppointmentCard(
                      booking: next,
                      timeZoneId: timeZoneId,
                      directory: directoryValue,
                      onTap: next == null
                          ? null
                          : () => context.push(
                              AppRoutes.patientAppointment(next.id),
                            ),
                    ),
                    SizedBox(height: tokens.space16),
                    AppButton(
                      label: 'Book appointment',
                      icon: Icons.add,
                      onPressed: () => context.push(AppRoutes.patientBook),
                      expand: true,
                    ),
                  ],
                );
                final laterColumn = Column(
                  crossAxisAlignment: CrossAxisAlignment.stretch,
                  children: [
                    Text('Later', style: theme.textTheme.titleLarge),
                    SizedBox(height: tokens.space12),
                    if (later.isEmpty)
                      Text(
                        next == null
                            ? 'No other appointments yet.'
                            : 'No more appointments coming up.',
                        style: theme.textTheme.bodyMedium?.copyWith(
                          color: theme.colorScheme.onSurfaceVariant,
                        ),
                      )
                    else
                      for (final booking in later)
                        Padding(
                          padding: EdgeInsets.only(bottom: tokens.space12),
                          child: AppointmentCard(
                            booking: booking,
                            timeZoneId: timeZoneId,
                            doctorName: directoryValue.doctorName(
                              booking.doctorId,
                            ),
                            serviceName: directoryValue.serviceName(
                              booking.serviceId,
                            ),
                            onTap: () => context.push(
                              AppRoutes.patientAppointment(booking.id),
                            ),
                          ),
                        ),
                  ],
                );
                if (!wide) {
                  return Column(
                    crossAxisAlignment: CrossAxisAlignment.stretch,
                    children: [
                      main,
                      SizedBox(height: tokens.space24),
                      laterColumn,
                    ],
                  );
                }
                return Row(
                  crossAxisAlignment: CrossAxisAlignment.start,
                  children: [
                    Expanded(flex: 3, child: main),
                    SizedBox(width: tokens.space24),
                    Expanded(flex: 2, child: laterColumn),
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

class _NextAppointmentCard extends ConsumerWidget {
  const _NextAppointmentCard({
    required this.booking,
    required this.timeZoneId,
    required this.directory,
    required this.onTap,
  });

  final Booking? booking;
  final String timeZoneId;
  final ClinicDirectory directory;
  final VoidCallback? onTap;

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final theme = Theme.of(context);
    final tokens = context.tokens;
    final paper = AppTheme.paperOnPine;
    final booking = this.booking;

    if (booking == null) {
      return AppCard(
        color: AppTheme.pine,
        child: Column(
          crossAxisAlignment: CrossAxisAlignment.start,
          children: [
            _HeroLabel(label: 'Next appointment', color: paper),
            SizedBox(height: tokens.space8),
            Text(
              'You have no upcoming appointments',
              style: theme.textTheme.titleLarge?.copyWith(color: paper),
            ),
            SizedBox(height: tokens.space8),
            Text(
              'When you request an appointment, it will appear here with its '
              'current status.',
              style: theme.textTheme.bodyMedium?.copyWith(
                color: paper.withValues(alpha: 0.78),
              ),
            ),
          ],
        ),
      );
    }

    final local = ClinicTime.fromUtc(booking.startDateTimeUtc, timeZoneId);
    return AppCard(
      color: AppTheme.pine,
      onTap: onTap,
      child: Column(
        crossAxisAlignment: CrossAxisAlignment.start,
        children: [
          _HeroLabel(label: 'Next appointment', color: paper),
          SizedBox(height: tokens.space16),
          Text(
            ClinicTime.date(local),
            style: theme.textTheme.bodyMedium?.copyWith(
              color: paper.withValues(alpha: 0.78),
            ),
          ),
          SizedBox(height: tokens.space4),
          Text(
            ClinicTime.time(local),
            style: theme.textTheme.displayLarge?.copyWith(
              color: paper,
              fontSize: 52,
              height: 1,
              fontFeatures: const [FontFeature.tabularFigures()],
            ),
          ),
          SizedBox(height: tokens.space16),
          Container(height: 1, color: paper.withValues(alpha: 0.18)),
          SizedBox(height: tokens.space16),
          Text(
            '${directory.doctorName(booking.doctorId)}, '
            '${directory.serviceName(booking.serviceId)}',
            style: theme.textTheme.bodyLarge?.copyWith(color: paper),
          ),
          SizedBox(height: tokens.space12),
          BookingStatusBadge(booking: booking),
          if (booking.isExpired) ...[
            SizedBox(height: tokens.space8),
            Text(
              'The request expired before it was confirmed.',
              style: theme.textTheme.bodySmall?.copyWith(
                color: paper.withValues(alpha: 0.7),
              ),
            ),
          ],
          SizedBox(height: tokens.space12),
          Row(
            children: [
              Text(
                'View details',
                style: theme.textTheme.labelLarge?.copyWith(color: paper),
              ),
              SizedBox(width: tokens.space8),
              Icon(Icons.arrow_forward, size: tokens.iconSmall, color: paper),
            ],
          ),
        ],
      ),
    );
  }
}

class _HeroLabel extends StatelessWidget {
  const _HeroLabel({required this.label, required this.color});

  final String label;
  final Color color;

  @override
  Widget build(BuildContext context) {
    final theme = Theme.of(context);
    return Row(
      children: [
        Expanded(
          child: Text(
            label,
            style: theme.textTheme.bodySmall?.copyWith(
              color: color.withValues(alpha: 0.68),
              letterSpacing: 0.2,
            ),
          ),
        ),
        Container(
          width: 6,
          height: 6,
          decoration: const BoxDecoration(
            color: AppTheme.clay,
            shape: BoxShape.circle,
          ),
        ),
      ],
    );
  }
}
