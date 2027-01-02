import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../../../app/theme/app_tokens.dart';
import '../../../core/errors/api_exception.dart';
import '../../../core/widgets/app_button.dart';
import '../../../core/widgets/app_confirm_dialog.dart';
import '../../../core/widgets/app_responsive_frame.dart';
import '../../../core/widgets/app_state_widgets.dart';
import '../../bookings/data/booking_providers.dart';
import '../../bookings/domain/booking.dart';
import '../../bookings/presentation/booking_actions.dart';
import '../../bookings/presentation/widgets/appointment_card.dart';
import '../../clinic/data/clinic_directory_provider.dart';
import '../../clinic/data/clinic_providers.dart';

class AdminBookingsScreen extends ConsumerStatefulWidget {
  const AdminBookingsScreen({super.key});

  @override
  ConsumerState<AdminBookingsScreen> createState() =>
      _AdminBookingsScreenState();
}

class _AdminBookingsScreenState extends ConsumerState<AdminBookingsScreen> {
  BookingStatus? _statusFilter;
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
      if (mounted) {
        setState(() => _error = error.message);
      }
    } catch (_) {
      if (mounted) {
        setState(() => _error = 'Something went wrong. Try again.');
      }
    } finally {
      if (mounted) {
        setState(() => _busyId = null);
      }
    }
  }

  Future<void> _cancel(Booking booking) async {
    final confirmed = await showAppConfirmDialog(
      context,
      title: 'Cancel appointment?',
      message:
          'This releases the time and notifies the patient through their '
          'appointment list.',
      confirmLabel: 'Cancel appointment',
      destructive: true,
    );
    if (!confirmed || !mounted) {
      return;
    }
    await _run(
      booking,
      () => ref
          .read(bookingActionsProvider)
          .cancel(booking.id, reason: CancellationReason.administratorRequest),
    );
  }

  Future<void> _noShow(Booking booking) async {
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
    final bookings = ref.watch(adminBookingsProvider);
    final timeZone = ref.watch(clinicTimeZoneProvider);
    final directory = ref.watch(clinicDirectoryProvider);
    final error = bookings.error ?? timeZone.error ?? directory.error;
    return Scaffold(
      appBar: AppBar(title: const Text('Bookings')),
      body: error != null
          ? AppErrorState(
              message: error is ApiException
                  ? error.message
                  : "We couldn't load bookings. Try again.",
              onRetry: () {
                ref.invalidate(adminBookingsProvider);
                ref.invalidate(clinicTimeZoneProvider);
                ref.invalidate(clinicDirectoryProvider);
              },
            )
          : !bookings.hasValue || !timeZone.hasValue || !directory.hasValue
          ? const AppLoadingIndicator(label: 'Loading bookings')
          : ListView(
              padding: EdgeInsets.all(tokens.space16),
              children: [
                AppResponsiveFrame(
                  child: Column(
                    crossAxisAlignment: CrossAxisAlignment.stretch,
                    children: [
                      Wrap(
                        spacing: tokens.space8,
                        runSpacing: tokens.space8,
                        children: [
                          ChoiceChip(
                            label: const Text('All'),
                            selected: _statusFilter == null,
                            onSelected: (_) =>
                                setState(() => _statusFilter = null),
                          ),
                          for (final status in BookingStatus.values)
                            ChoiceChip(
                              label: Text(_statusLabel(status)),
                              selected: _statusFilter == status,
                              onSelected: (_) =>
                                  setState(() => _statusFilter = status),
                            ),
                        ],
                      ),
                      SizedBox(height: tokens.space16),
                      if (_error != null) ...[
                        AppErrorBanner(message: _error!),
                        SizedBox(height: tokens.space16),
                      ],
                      Builder(
                        builder: (context) {
                          final visible = bookings.requireValue
                              .where(
                                (booking) =>
                                    _statusFilter == null ||
                                    booking.status == _statusFilter,
                              )
                              .toList();
                          if (visible.isEmpty) {
                            return const AppEmptyState(
                              icon: Icons.event_note_outlined,
                              title: 'No bookings',
                              message: 'No bookings match this filter.',
                            );
                          }
                          return Column(
                            crossAxisAlignment: CrossAxisAlignment.stretch,
                            children: [
                              for (final booking in visible)
                                Padding(
                                  padding: EdgeInsets.only(
                                    bottom: tokens.space16,
                                  ),
                                  child: Column(
                                    crossAxisAlignment:
                                        CrossAxisAlignment.stretch,
                                    children: [
                                      AppointmentCard(
                                        booking: booking,
                                        timeZoneId: timeZone.requireValue,
                                        doctorName: directory.requireValue
                                            .doctorName(booking.doctorId),
                                        serviceName: directory.requireValue
                                            .serviceName(booking.serviceId),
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
                                                          .read(
                                                            bookingActionsProvider,
                                                          )
                                                          .confirm(booking.id),
                                                    )
                                                  : null,
                                            ),
                                          if (booking.canBeCompleted)
                                            AppButton(
                                              label: 'Complete',
                                              variant:
                                                  AppButtonVariant.secondary,
                                              isLoading: _busyId == booking.id,
                                              onPressed: _busyId == null
                                                  ? () => _run(
                                                      booking,
                                                      () => ref
                                                          .read(
                                                            bookingActionsProvider,
                                                          )
                                                          .complete(booking.id),
                                                    )
                                                  : null,
                                            ),
                                          if (booking.canBeMarkedNoShow)
                                            AppButton(
                                              label: 'No-show',
                                              variant:
                                                  AppButtonVariant.destructive,
                                              onPressed: _busyId == null
                                                  ? () => _noShow(booking)
                                                  : null,
                                            ),
                                          if (booking.canCancel)
                                            AppButton(
                                              label: 'Cancel',
                                              variant:
                                                  AppButtonVariant.destructive,
                                              onPressed: _busyId == null
                                                  ? () => _cancel(booking)
                                                  : null,
                                            ),
                                        ],
                                      ),
                                    ],
                                  ),
                                ),
                            ],
                          );
                        },
                      ),
                      if (theme.brightness == Brightness.dark)
                        SizedBox(height: tokens.space8),
                    ],
                  ),
                ),
              ],
            ),
    );
  }

  String _statusLabel(BookingStatus status) => switch (status) {
    BookingStatus.pending => 'Awaiting',
    BookingStatus.confirmed => 'Confirmed',
    BookingStatus.cancelled => 'Cancelled',
    BookingStatus.completed => 'Completed',
    BookingStatus.noShow => 'Missed',
  };
}
