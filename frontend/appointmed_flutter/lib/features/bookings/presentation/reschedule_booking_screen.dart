import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';

import '../../../app/theme/app_tokens.dart';
import '../../../core/errors/api_exception.dart';
import '../../../core/utils/clinic_time.dart';
import '../../../core/widgets/app_button.dart';
import '../../../core/widgets/app_responsive_frame.dart';
import '../../../core/widgets/app_state_widgets.dart';
import '../../availability/data/availability_providers.dart';
import '../../availability/domain/availability_models.dart';
import '../../availability/presentation/widgets/availability_date_selector.dart';
import '../../availability/presentation/widgets/time_slot_selector.dart';
import '../../clinic/data/clinic_directory_provider.dart';
import '../../clinic/data/clinic_providers.dart';
import '../data/booking_providers.dart';
import '../domain/booking.dart';
import 'booking_actions.dart';

class RescheduleBookingScreen extends ConsumerWidget {
  const RescheduleBookingScreen({super.key, required this.bookingId});

  final String bookingId;

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final booking = ref.watch(bookingProvider(bookingId));
    final timeZone = ref.watch(clinicTimeZoneProvider);
    final directory = ref.watch(clinicDirectoryProvider);
    return Scaffold(
      appBar: AppBar(title: const Text('Reschedule appointment')),
      body: booking.when(
        loading: () => const AppLoadingIndicator(label: 'Loading appointment'),
        error: (error, _) => AppErrorState(
          message: error is ApiException
              ? error.message
              : "We couldn't load this appointment.",
          onRetry: () => ref.invalidate(bookingProvider(bookingId)),
        ),
        data: (booking) {
          if (timeZone.hasError || directory.hasError) {
            return AppErrorState(
              message: "We couldn't load the appointment details.",
              onRetry: () {
                ref.invalidate(clinicTimeZoneProvider);
                ref.invalidate(clinicDirectoryProvider);
              },
            );
          }
          if (!timeZone.hasValue || !directory.hasValue) {
            return const AppLoadingIndicator(label: 'Loading appointment');
          }
          return _RescheduleForm(
            booking: booking,
            timeZoneId: timeZone.requireValue,
            doctorName: directory.requireValue.doctorName(booking.doctorId),
            serviceName: directory.requireValue.serviceName(booking.serviceId),
          );
        },
      ),
    );
  }
}

class _RescheduleForm extends ConsumerStatefulWidget {
  const _RescheduleForm({
    required this.booking,
    required this.timeZoneId,
    required this.doctorName,
    required this.serviceName,
  });

  final Booking booking;
  final String timeZoneId;
  final String doctorName;
  final String serviceName;

  @override
  ConsumerState<_RescheduleForm> createState() => _RescheduleFormState();
}

class _RescheduleFormState extends ConsumerState<_RescheduleForm> {
  String? _date;
  AvailableSlot? _slot;
  bool _busy = false;
  String? _error;

  AvailabilityQuery _datesQuery() {
    final now = ClinicTime.now(widget.timeZoneId);
    return AvailabilityQuery(
      doctorId: widget.booking.doctorId,
      serviceId: widget.booking.serviceId,
      from: ClinicTime.dateKey(now),
      to: ClinicTime.dateKey(now.add(const Duration(days: 13))),
    );
  }

  SlotQuery? _slotsQuery() {
    final date = _date;
    if (date == null) {
      return null;
    }
    return SlotQuery(
      doctorId: widget.booking.doctorId,
      serviceId: widget.booking.serviceId,
      date: date,
    );
  }

  Future<void> _submit() async {
    final slot = _slot;
    final query = _slotsQuery();
    if (slot == null || query == null || _busy) {
      return;
    }
    setState(() {
      _busy = true;
      _error = null;
    });
    try {
      ref.invalidate(availabilitySlotsProvider(query));
      final fresh = await ref.read(availabilitySlotsProvider(query).future);
      final stillAvailable = fresh.slots.any(
        (candidate) => candidate.startDateTimeUtc == slot.startDateTimeUtc,
      );
      if (!stillAvailable) {
        ref.invalidate(availabilityDatesProvider);
        if (!mounted) {
          return;
        }
        setState(() {
          _slot = null;
          _error = 'That time was just booked. Choose another.';
        });
        return;
      }
      await ref
          .read(bookingActionsProvider)
          .reschedule(
            id: widget.booking.id,
            startDateTimeUtc: slot.startDateTimeUtc,
          );
      if (!mounted) {
        return;
      }
      ScaffoldMessenger.of(context).showSnackBar(
        const SnackBar(
          content: Text('Reschedule requested. The clinic will confirm again.'),
        ),
      );
      context.pop();
    } on ApiException catch (error) {
      if (!mounted) {
        return;
      }
      if (error.isConflict) {
        ref.invalidate(availabilityDatesProvider);
        ref.invalidate(availabilitySlotsProvider(query));
      }
      setState(() {
        _error = error.isConflict
            ? 'That time was just booked. Choose another.'
            : error.message;
        if (error.isConflict) {
          _slot = null;
        }
      });
    } catch (_) {
      if (!mounted) {
        return;
      }
      setState(() => _error = 'Something went wrong. Try again.');
    } finally {
      if (mounted) {
        setState(() => _busy = false);
      }
    }
  }

  @override
  Widget build(BuildContext context) {
    final theme = Theme.of(context);
    final tokens = context.tokens;
    final now = ClinicTime.now(widget.timeZoneId);
    final days = List.generate(
      14,
      (index) => ClinicTime.atLocalDate(
        ClinicTime.dateKey(now.add(Duration(days: index))),
        widget.timeZoneId,
      ),
    );
    final datesQuery = _datesQuery();
    final dates = ref.watch(availabilityDatesProvider(datesQuery));
    final slotsQuery = _slotsQuery();

    return SingleChildScrollView(
      padding: EdgeInsets.all(tokens.space16),
      child: AppResponsiveFrame(
        maxWidth: tokens.formMaxWidth,
        child: Column(
          crossAxisAlignment: CrossAxisAlignment.stretch,
          children: [
            Text('Choose a new time', style: theme.textTheme.headlineMedium),
            SizedBox(height: tokens.space8),
            Text(
              '${widget.doctorName} · ${widget.serviceName}',
              style: theme.textTheme.bodyMedium,
            ),
            SizedBox(height: tokens.space4),
            Text(
              ClinicTime.timeZoneName(widget.timeZoneId),
              style: theme.textTheme.bodySmall,
            ),
            SizedBox(height: tokens.space16),
            dates.when(
              loading: () => const AppLoadingIndicator(label: 'Loading dates'),
              error: (error, _) => AppErrorState(
                message: error is ApiException
                    ? error.message
                    : "We couldn't load available dates. Try again.",
                onRetry: () =>
                    ref.invalidate(availabilityDatesProvider(datesQuery)),
              ),
              data: (result) {
                final counts = {
                  for (final date in result.dates)
                    date.date: date.availableSlotCount,
                };
                return AvailabilityDateSelector(
                  days: days,
                  availableCounts: counts,
                  selectedDate: _date,
                  onSelected: (date) => setState(() {
                    _date = date;
                    _slot = null;
                    _error = null;
                  }),
                );
              },
            ),
            if (slotsQuery != null) ...[
              SizedBox(height: tokens.space24),
              if (_date != null)
                Text(
                  ClinicTime.longDate(
                    ClinicTime.atLocalDate(_date!, widget.timeZoneId),
                  ),
                  style: theme.textTheme.titleMedium,
                ),
              SizedBox(height: tokens.space8),
              ref
                  .watch(availabilitySlotsProvider(slotsQuery))
                  .when(
                    loading: () => const AppLoadingIndicator(
                      label: 'Loading available times',
                    ),
                    error: (error, _) => AppErrorState(
                      message: error is ApiException
                          ? error.message
                          : "We couldn't load available times. Try again.",
                      onRetry: () =>
                          ref.invalidate(availabilitySlotsProvider(slotsQuery)),
                    ),
                    data: (result) => TimeSlotSelector(
                      slots: result.slots,
                      selectedStartUtc: _slot?.startDateTimeUtc,
                      dateLabel: ClinicTime.longDate(
                        ClinicTime.atLocalDate(result.date, widget.timeZoneId),
                      ),
                      onSelected: (slot) => setState(() {
                        _slot = slot;
                        _error = null;
                      }),
                    ),
                  ),
            ],
            if (_error != null) ...[
              SizedBox(height: tokens.space16),
              AppErrorBanner(message: _error!),
            ],
            SizedBox(height: tokens.space24),
            AppButton(
              label: 'Request new time',
              onPressed: _slot == null || _busy ? null : _submit,
              isLoading: _busy,
              expand: true,
            ),
          ],
        ),
      ),
    );
  }
}
