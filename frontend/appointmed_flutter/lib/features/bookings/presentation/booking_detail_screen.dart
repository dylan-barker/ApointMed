import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';

import '../../../app/router/app_routes.dart';
import '../../../app/theme/app_tokens.dart';
import '../../../core/errors/api_exception.dart';
import '../../../core/utils/clinic_time.dart';
import '../../../core/widgets/app_button.dart';
import '../../../core/widgets/app_card.dart';
import '../../../core/widgets/app_confirm_dialog.dart';
import '../../../core/widgets/app_responsive_frame.dart';
import '../../../core/widgets/app_state_widgets.dart';
import '../../clinic/data/clinic_directory_provider.dart';
import '../../clinic/data/clinic_providers.dart';
import '../data/booking_providers.dart';
import '../domain/booking.dart';
import 'booking_actions.dart';
import 'widgets/status_badge.dart';

class BookingDetailScreen extends ConsumerStatefulWidget {
  const BookingDetailScreen({super.key, required this.bookingId});

  final String bookingId;

  @override
  ConsumerState<BookingDetailScreen> createState() =>
      _BookingDetailScreenState();
}

class _BookingDetailScreenState extends ConsumerState<BookingDetailScreen> {
  bool _busy = false;
  String? _error;

  Future<void> _cancel() async {
    final confirmed = await showAppConfirmDialog(
      context,
      title: 'Cancel appointment?',
      message: 'This releases the time for someone else. You cannot undo this.',
      confirmLabel: 'Cancel appointment',
      destructive: true,
    );
    if (!confirmed || !mounted) {
      return;
    }
    setState(() {
      _busy = true;
      _error = null;
    });
    try {
      await ref.read(bookingActionsProvider).cancel(widget.bookingId);
      if (!mounted) {
        return;
      }
      ScaffoldMessenger.of(
        context,
      ).showSnackBar(const SnackBar(content: Text('Appointment cancelled.')));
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
        setState(() => _busy = false);
      }
    }
  }

  @override
  Widget build(BuildContext context) {
    final tokens = context.tokens;
    final booking = ref.watch(bookingProvider(widget.bookingId));
    final timeZone = ref.watch(clinicTimeZoneProvider);
    final directory = ref.watch(clinicDirectoryProvider);
    return Scaffold(
      appBar: AppBar(title: const Text('Appointment')),
      body: booking.when(
        loading: () => const AppLoadingIndicator(label: 'Loading appointment'),
        error: (error, _) => AppErrorState(
          message: error is ApiException
              ? error.message
              : "We couldn't load this appointment.",
          onRetry: () => ref.invalidate(bookingProvider(widget.bookingId)),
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
          final timeZoneId = timeZone.requireValue;
          final directoryValue = directory.requireValue;
          final local = ClinicTime.fromUtc(
            booking.startDateTimeUtc,
            timeZoneId,
          );
          return SingleChildScrollView(
            padding: EdgeInsets.all(tokens.space16),
            child: AppResponsiveFrame(
              maxWidth: tokens.formMaxWidth,
              child: Column(
                crossAxisAlignment: CrossAxisAlignment.stretch,
                children: [
                  BookingStatusBadge(booking: booking),
                  if (booking.isExpired) ...[
                    SizedBox(height: tokens.space8),
                    Text(
                      'The request expired before it was confirmed.',
                      style: Theme.of(context).textTheme.bodyMedium,
                    ),
                  ],
                  SizedBox(height: tokens.space16),
                  AppCard(
                    child: Column(
                      crossAxisAlignment: CrossAxisAlignment.start,
                      children: [
                        Text(
                          ClinicTime.longDate(local),
                          style: Theme.of(context).textTheme.titleLarge,
                        ),
                        SizedBox(height: tokens.space4),
                        Text(
                          ClinicTime.time(local),
                          style: Theme.of(context).textTheme.headlineMedium,
                        ),
                        SizedBox(height: tokens.space4),
                        Text(
                          ClinicTime.timeZoneName(timeZoneId),
                          style: Theme.of(context).textTheme.bodySmall,
                        ),
                        SizedBox(height: tokens.space16),
                        _InfoRow(
                          label: 'Doctor',
                          value: directoryValue.doctorName(booking.doctorId),
                        ),
                        _InfoRow(
                          label: 'Service',
                          value: directoryValue.serviceName(booking.serviceId),
                        ),
                        _InfoRow(
                          label: 'Price',
                          value:
                              'R ${booking.priceAtBooking.toStringAsFixed(2)}',
                        ),
                        if (booking.status == BookingStatus.pending)
                          const _InfoRow(
                            label: 'Confirmation',
                            value: 'The clinic has not confirmed this request yet.',
                          ),
                        if (booking.pendingExpiresAtUtc != null &&
                            booking.status == BookingStatus.pending)
                          _InfoRow(
                            label: 'Hold expires',
                            value: ClinicTime.dateTime(
                              ClinicTime.fromUtc(
                                booking.pendingExpiresAtUtc!,
                                timeZoneId,
                              ),
                            ),
                          ),
                        if (booking.notes != null && booking.notes!.isNotEmpty)
                          _InfoRow(label: 'Notes', value: booking.notes!),
                      ],
                    ),
                  ),
                  if (_error != null) ...[
                    SizedBox(height: tokens.space16),
                    AppErrorBanner(message: _error!),
                  ],
                  if (booking.canReschedule) ...[
                    SizedBox(height: tokens.space24),
                    AppButton(
                      label: 'Reschedule',
                      variant: AppButtonVariant.secondary,
                      onPressed: _busy
                          ? null
                          : () => context.push(
                              AppRoutes.patientReschedule(booking.id),
                            ),
                      expand: true,
                    ),
                  ],
                  if (booking.canCancel) ...[
                    SizedBox(height: tokens.space12),
                    AppButton(
                      label: 'Cancel appointment',
                      variant: AppButtonVariant.destructive,
                      onPressed: _busy ? null : _cancel,
                      isLoading: _busy,
                      expand: true,
                    ),
                  ],
                  SizedBox(height: tokens.space32),
                ],
              ),
            ),
          );
        },
      ),
    );
  }
}

class _InfoRow extends StatelessWidget {
  const _InfoRow({required this.label, required this.value});

  final String label;
  final String value;

  @override
  Widget build(BuildContext context) {
    final theme = Theme.of(context);
    final tokens = context.tokens;
    return Padding(
      padding: EdgeInsets.only(bottom: tokens.space12),
      child: Row(
        crossAxisAlignment: CrossAxisAlignment.start,
        children: [
          SizedBox(
            width: 110,
            child: Text(
              label,
              style: theme.textTheme.bodyMedium?.copyWith(
                color: theme.colorScheme.onSurfaceVariant,
              ),
            ),
          ),
          Expanded(child: Text(value, style: theme.textTheme.bodyMedium)),
        ],
      ),
    );
  }
}
