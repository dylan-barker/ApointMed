import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../../../app/theme/app_tokens.dart';
import '../../../core/errors/api_exception.dart';
import '../../../core/widgets/app_button.dart';
import '../../../core/widgets/app_confirm_dialog.dart';
import '../../../core/widgets/app_responsive_frame.dart';
import '../../../core/widgets/app_state_widgets.dart';
import '../../authentication/presentation/auth_controller.dart';
import '../../clinic/data/clinic_directory_provider.dart';
import '../../clinic/data/clinic_providers.dart';
import '../data/booking_providers.dart';
import '../domain/booking.dart';
import 'booking_actions.dart';
import 'widgets/appointment_card.dart';

class DoctorScheduleScreen extends ConsumerStatefulWidget {
  const DoctorScheduleScreen({super.key});

  @override
  ConsumerState<DoctorScheduleScreen> createState() =>
      _DoctorScheduleScreenState();
}

class _DoctorScheduleScreenState extends ConsumerState<DoctorScheduleScreen> {
  String? _busyId;
  String? _error;

  Future<void> _run(Booking booking, Future<Booking> Function() action) async {
    setState(() {
      _busyId = booking.id;
      _error = null;
    });
    try {
      await action();
    } on ApiException catch (error) {
      if (!mounted) {
        return;
      }
      setState(() => _error = error.message);
    } catch (_) {
      if (!mounted) {
        return;
      }
      setState(() => _error = 'Something went wrong. Try again.');
    } finally {
      if (mounted) {
        setState(() => _busyId = null);
      }
    }
  }

  Future<void> _markNoShow(Booking booking) async {
    final confirmed = await showAppConfirmDialog(
      context,
      title: 'Mark as missed?',
      message: 'This records that the patient did not attend.',
      confirmLabel: 'Mark missed',
      destructive: true,
    );
    if (!confirmed || !mounted) {
      return;
    }
    await _run(
      booking,
      () => ref.read(bookingActionsProvider).markNoShow(booking.id),
    );
  }

  @override
  Widget build(BuildContext context) {
    final theme = Theme.of(context);
    final tokens = context.tokens;
    final user = ref.watch(authControllerProvider).value?.user;
    final bookings = ref.watch(doctorTodayScheduleProvider);
    final timeZone = ref.watch(clinicTimeZoneProvider);
    final directory = ref.watch(clinicDirectoryProvider);
    final error = bookings.error ?? timeZone.error ?? directory.error;

    if (error != null) {
      return AppErrorState(
        message: error is ApiException
            ? error.message
            : "We couldn't load today's schedule. Try again.",
        onRetry: () {
          ref.invalidate(doctorTodayScheduleProvider);
          ref.invalidate(clinicTimeZoneProvider);
          ref.invalidate(clinicDirectoryProvider);
        },
      );
    }
    if (!bookings.hasValue || !timeZone.hasValue || !directory.hasValue) {
      return const AppLoadingIndicator(label: 'Loading schedule');
    }
    final items = bookings.requireValue;
    final timeZoneId = timeZone.requireValue;
    final directoryValue = directory.requireValue;

    return SingleChildScrollView(
      child: AppResponsiveFrame(
        child: Column(
          crossAxisAlignment: CrossAxisAlignment.stretch,
          children: [
            SizedBox(height: tokens.space24),
            Text("Today's schedule", style: theme.textTheme.headlineMedium),
            SizedBox(height: tokens.space8),
            Text(
              'Welcome, Dr ${user?.lastName ?? ''}'.trim(),
              style: theme.textTheme.bodyMedium?.copyWith(
                color: theme.colorScheme.onSurfaceVariant,
              ),
            ),
            SizedBox(height: tokens.space24),
            if (_error != null) ...[
              AppErrorBanner(message: _error!),
              SizedBox(height: tokens.space16),
            ],
            if (items.isEmpty) ...[
              Text(
                'No appointments scheduled',
                style: theme.textTheme.titleLarge,
              ),
              SizedBox(height: tokens.space8),
              Text(
                "Pending requests and today's confirmed appointments will "
                'appear here in time order.',
                style: theme.textTheme.bodyMedium?.copyWith(
                  color: theme.colorScheme.onSurfaceVariant,
                ),
              ),
            ] else
              for (final booking in items)
                Padding(
                  padding: EdgeInsets.only(bottom: tokens.space16),
                  child: Column(
                    crossAxisAlignment: CrossAxisAlignment.stretch,
                    children: [
                      AppointmentCard(
                        booking: booking,
                        timeZoneId: timeZoneId,
                        doctorName: directoryValue.doctorName(booking.doctorId),
                        serviceName: directoryValue.serviceName(
                          booking.serviceId,
                        ),
                      ),
                      SizedBox(height: tokens.space8),
                      Wrap(
                        spacing: tokens.space8,
                        runSpacing: tokens.space8,
                        children: [
                          if (booking.canBeConfirmed)
                            AppButton(
                              label: 'Confirm',
                              icon: Icons.check,
                              isLoading: _busyId == booking.id,
                              onPressed: _busyId == null
                                  ? () => _run(
                                      booking,
                                      () => ref
                                          .read(bookingActionsProvider)
                                          .confirm(booking.id),
                                    )
                                  : null,
                            ),
                          if (booking.canBeCompleted)
                            AppButton(
                              label: 'Complete',
                              variant: AppButtonVariant.secondary,
                              isLoading: _busyId == booking.id,
                              onPressed: _busyId == null
                                  ? () => _run(
                                      booking,
                                      () => ref
                                          .read(bookingActionsProvider)
                                          .complete(booking.id),
                                    )
                                  : null,
                            ),
                          if (booking.canBeMarkedNoShow)
                            AppButton(
                              label: 'No-show',
                              variant: AppButtonVariant.destructive,
                              onPressed: _busyId == null
                                  ? () => _markNoShow(booking)
                                  : null,
                            ),
                        ],
                      ),
                    ],
                  ),
                ),
            SizedBox(height: tokens.space32),
          ],
        ),
      ),
    );
  }
}
