import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';

import '../../../app/router/app_routes.dart';
import '../../../app/theme/app_tokens.dart';
import '../../../core/errors/api_exception.dart';
import '../../../core/utils/clinic_time.dart';
import '../../../core/widgets/app_button.dart';
import '../../../core/widgets/app_card.dart';
import '../../../core/widgets/app_responsive_frame.dart';
import '../../../core/widgets/app_state_widgets.dart';
import '../../availability/data/availability_providers.dart';
import '../../availability/presentation/widgets/availability_date_selector.dart';
import '../../availability/presentation/widgets/time_slot_selector.dart';
import '../../clinic/data/clinic_providers.dart';
import '../../doctors/data/doctor_providers.dart';
import '../../doctors/presentation/widgets/doctor_card.dart';
import 'booking_flow_controller.dart';
import 'widgets/status_badge.dart';

class BookingFlowScreen extends ConsumerWidget {
  const BookingFlowScreen({super.key});

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final tokens = context.tokens;
    final flow = ref.watch(bookingFlowProvider);

    final Widget body = switch (flow.step) {
      1 => const _DoctorStep(),
      2 => _ServiceStep(flow: flow),
      3 => _DateStep(flow: flow),
      4 => _TimeStep(flow: flow),
      5 => _ReviewStep(flow: flow),
      _ => _ReceiptStep(flow: flow),
    };

    return PopScope(
      canPop: flow.step <= 1 || flow.step > 5,
      onPopInvokedWithResult: (didPop, _) {
        if (!didPop && flow.step > 1 && flow.step <= 5) {
          ref.read(bookingFlowProvider.notifier).goBack();
        }
      },
      child: Scaffold(
        appBar: AppBar(
          title: const Text('Book appointment'),
          leading: BackButton(
            onPressed: () {
              if (flow.step > 1 && flow.step <= 5) {
                ref.read(bookingFlowProvider.notifier).goBack();
              } else {
                context.pop();
              }
            },
          ),
        ),
        body: Column(
          children: [
            if (flow.step <= 5)
              Padding(
                padding: EdgeInsets.fromLTRB(
                  tokens.space16,
                  tokens.space16,
                  tokens.space16,
                  0,
                ),
                child: AppResponsiveFrame(
                  child: Column(
                    crossAxisAlignment: CrossAxisAlignment.start,
                    children: [
                      Text(
                        'Step ${flow.step} of 5',
                        style: Theme.of(context).textTheme.labelLarge,
                      ),
                      SizedBox(height: tokens.space8),
                      Row(
                        children: [
                          for (var step = 1; step <= 5; step++)
                            Expanded(
                              child: Padding(
                                padding: EdgeInsets.only(
                                  right: step == 5 ? 0 : tokens.space4,
                                ),
                                child: Container(
                                  height: 4,
                                  color: step <= flow.step
                                      ? Theme.of(context).colorScheme.primary
                                      : Theme.of(context)
                                            .colorScheme
                                            .outlineVariant,
                                ),
                              ),
                            ),
                        ],
                      ),
                    ],
                  ),
                ),
              ),
            Expanded(child: body),
          ],
        ),
      ),
    );
  }
}

class _DoctorStep extends ConsumerStatefulWidget {
  const _DoctorStep();

  @override
  ConsumerState<_DoctorStep> createState() => _DoctorStepState();
}

class _DoctorStepState extends ConsumerState<_DoctorStep> {
  String _search = '';

  @override
  Widget build(BuildContext context) {
    final tokens = context.tokens;
    final doctors = ref.watch(doctorsProvider);
    return doctors.when(
      loading: () => const AppLoadingIndicator(label: 'Loading doctors'),
      error: (error, _) => AppErrorState(
        message: error is ApiException
            ? error.message
            : "We couldn't load doctors. Try again.",
        onRetry: () => ref.invalidate(doctorsProvider),
      ),
      data: (all) {
        final active = all.where((doctor) => doctor.isActive).toList();
        final query = _search.trim().toLowerCase();
        final visible = active.where((doctor) {
          if (query.isEmpty) {
            return true;
          }
          final haystack = [
            doctor.firstName,
            doctor.lastName,
            ...doctor.specialties.map((specialty) => specialty.name),
          ].join(' ').toLowerCase();
          return haystack.contains(query);
        }).toList();
        return Scrollbar(
          child: ListView(
            padding: EdgeInsets.all(tokens.space16),
            children: [
              AppResponsiveFrame(
                child: Column(
                  crossAxisAlignment: CrossAxisAlignment.stretch,
                  children: [
                    TextField(
                      decoration: const InputDecoration(
                        labelText: 'Search doctors or specialties',
                        prefixIcon: Icon(Icons.search),
                      ),
                      onChanged: (value) => setState(() => _search = value),
                    ),
                    SizedBox(height: tokens.space16),
                    if (visible.isEmpty)
                      const Padding(
                        padding: EdgeInsets.only(top: 48),
                        child: AppEmptyState(
                          icon: Icons.medical_services_outlined,
                          title: 'No doctors found',
                          message: 'Try a different name or specialty.',
                        ),
                      )
                    else
                      LayoutBuilder(
                        builder: (context, constraints) {
                          final columns = constraints.maxWidth >= 1024
                              ? 3
                              : constraints.maxWidth >= 600
                              ? 2
                              : 1;
                          final spacing = tokens.space16;
                          final cardWidth =
                              (constraints.maxWidth - spacing * (columns - 1)) /
                              columns;
                          return Wrap(
                            spacing: spacing,
                            runSpacing: spacing,
                            children: [
                              for (final doctor in visible)
                                SizedBox(
                                  width: cardWidth,
                                  child: DoctorCard(
                                    doctor: doctor,
                                    trailing: Icon(
                                      Icons.chevron_right,
                                      color: Theme.of(context)
                                          .colorScheme
                                          .onSurfaceVariant,
                                    ),
                                    onTap: () => ref
                                        .read(bookingFlowProvider.notifier)
                                        .selectDoctor(doctor),
                                  ),
                                ),
                            ],
                          );
                        },
                      ),
                  ],
                ),
              ),
            ],
          ),
        );
      },
    );
  }
}

class _ServiceStep extends ConsumerWidget {
  const _ServiceStep({required this.flow});

  final BookingFlowState flow;

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final theme = Theme.of(context);
    final tokens = context.tokens;
    final doctor = flow.doctor!;
    final services = doctor.activeServices;
    return ListView(
      padding: EdgeInsets.all(tokens.space16),
      children: [
        AppResponsiveFrame(
          child: Column(
            crossAxisAlignment: CrossAxisAlignment.stretch,
            children: [
              DoctorCard(doctor: doctor),
              SizedBox(height: tokens.space24),
              Text('Choose a service', style: theme.textTheme.titleLarge),
              SizedBox(height: tokens.space12),
              if (services.isEmpty)
                const AppEmptyState(
                  icon: Icons.medical_services_outlined,
                  title: 'No services available',
                  message: 'This doctor has no bookable services yet.',
                )
              else
                for (final service in services)
                  Padding(
                    padding: EdgeInsets.only(bottom: tokens.space12),
                    child: AppCard(
                      onTap: () => ref
                          .read(bookingFlowProvider.notifier)
                          .selectService(service),
                      child: Row(
                        children: [
                          Expanded(
                            child: Column(
                              crossAxisAlignment: CrossAxisAlignment.start,
                              children: [
                                Text(
                                  service.name,
                                  style: theme.textTheme.titleMedium,
                                ),
                                SizedBox(height: tokens.space4),
                                Text(
                                  '${service.durationMinutes} minutes · '
                                  'R ${service.price.toStringAsFixed(2)}',
                                  style: theme.textTheme.bodyMedium?.copyWith(
                                    color: theme.colorScheme.onSurfaceVariant,
                                  ),
                                ),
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
                  ),
            ],
          ),
        ),
      ],
    );
  }
}

class _DateStep extends ConsumerWidget {
  const _DateStep({required this.flow});

  final BookingFlowState flow;

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final theme = Theme.of(context);
    final tokens = context.tokens;
    final timeZone = ref.watch(clinicTimeZoneProvider);
    return timeZone.when(
      loading: () => const AppLoadingIndicator(label: 'Loading dates'),
      error: (error, _) => AppErrorState(
        message: error is ApiException
            ? error.message
            : "We couldn't load the clinic calendar.",
        onRetry: () => ref.invalidate(clinicTimeZoneProvider),
      ),
      data: (timeZoneId) {
        final now = ClinicTime.now(timeZoneId);
        final days = List.generate(
          14,
          (index) => ClinicTime.atLocalDate(
            ClinicTime.dateKey(now.add(Duration(days: index))),
            timeZoneId,
          ),
        );
        final query = AvailabilityQuery(
          doctorId: flow.doctor!.id,
          serviceId: flow.service!.id,
          from: ClinicTime.dateKey(now),
          to: ClinicTime.dateKey(now.add(const Duration(days: 13))),
        );
        final dates = ref.watch(availabilityDatesProvider(query));
        return dates.when(
          loading: () => const AppLoadingIndicator(label: 'Loading dates'),
          error: (error, _) => AppErrorState(
            message: error is ApiException
                ? error.message
                : "We couldn't load available dates. Try again.",
            onRetry: () => ref.invalidate(availabilityDatesProvider(query)),
          ),
          data: (available) {
            final counts = {
              for (final date in available.dates)
                date.date: date.availableSlotCount,
            };
            final selector = Column(
              crossAxisAlignment: CrossAxisAlignment.stretch,
              children: [
                Text('Choose a date', style: theme.textTheme.titleLarge),
                SizedBox(height: tokens.space8),
                Text(
                  ClinicTime.timeZoneName(timeZoneId),
                  style: theme.textTheme.bodySmall,
                ),
                SizedBox(height: tokens.space16),
                AvailabilityDateSelector(
                  days: days,
                  availableCounts: counts,
                  selectedDate: flow.date,
                  onSelected: (date) =>
                      ref.read(bookingFlowProvider.notifier).selectDate(date),
                ),
                SizedBox(height: tokens.space16),
                Text(
                  'Dates without available times are unavailable and '
                  'cannot be selected.',
                  style: theme.textTheme.bodySmall,
                ),
              ],
            );
            final summary = _BookingSummary(
              flow: flow,
              dateLabel: flow.date == null
                  ? null
                  : ClinicTime.longDate(
                      ClinicTime.atLocalDate(flow.date!, timeZoneId),
                    ),
              timeZoneId: timeZoneId,
            );
            return SingleChildScrollView(
              padding: EdgeInsets.all(tokens.space16),
              child: AppResponsiveFrame(
                child: LayoutBuilder(
                  builder: (context, constraints) {
                    if (constraints.maxWidth < 600) {
                      return Column(
                        crossAxisAlignment: CrossAxisAlignment.stretch,
                        children: [
                          selector,
                          SizedBox(height: tokens.space24),
                          summary,
                        ],
                      );
                    }
                    return Row(
                      crossAxisAlignment: CrossAxisAlignment.start,
                      children: [
                        Expanded(flex: 3, child: selector),
                        SizedBox(width: tokens.space24),
                        Expanded(flex: 2, child: summary),
                      ],
                    );
                  },
                ),
              ),
            );
          },
        );
      },
    );
  }
}

class _TimeStep extends ConsumerWidget {
  const _TimeStep({required this.flow});

  final BookingFlowState flow;

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final theme = Theme.of(context);
    final tokens = context.tokens;
    final timeZone = ref.watch(clinicTimeZoneProvider);
    return timeZone.when(
      loading: () => const AppLoadingIndicator(label: 'Loading times'),
      error: (error, _) => AppErrorState(
        message: error is ApiException
            ? error.message
            : "We couldn't load the clinic calendar.",
        onRetry: () => ref.invalidate(clinicTimeZoneProvider),
      ),
      data: (timeZoneId) {
        final query = SlotQuery(
          doctorId: flow.doctor!.id,
          serviceId: flow.service!.id,
          date: flow.date!,
        );
        final slots = ref.watch(availabilitySlotsProvider(query));
        final dateLabel = ClinicTime.longDate(
          ClinicTime.atLocalDate(flow.date!, timeZoneId),
        );
        final slotSection = Column(
          crossAxisAlignment: CrossAxisAlignment.stretch,
          children: [
            Text('Choose a time', style: theme.textTheme.titleLarge),
            SizedBox(height: tokens.space8),
            Text(dateLabel, style: theme.textTheme.titleMedium),
            SizedBox(height: tokens.space4),
            Text(
              ClinicTime.timeZoneName(timeZoneId),
              style: theme.textTheme.bodySmall,
            ),
            if (flow.error != null) ...[
              SizedBox(height: tokens.space16),
              AppErrorBanner(message: flow.error!),
            ],
            SizedBox(height: tokens.space16),
            slots.when(
              loading: () =>
                  const AppLoadingIndicator(label: 'Loading available times'),
              error: (error, _) => AppErrorState(
                message: error is ApiException
                    ? error.message
                    : "We couldn't load available times. Try again.",
                onRetry: () => ref.invalidate(availabilitySlotsProvider(query)),
              ),
              data: (result) => TimeSlotSelector(
                slots: result.slots,
                selectedStartUtc: flow.slot?.startDateTimeUtc,
                dateLabel: dateLabel,
                onSelected: (slot) =>
                    ref.read(bookingFlowProvider.notifier).selectSlot(slot),
              ),
            ),
          ],
        );
        final summary = _BookingSummary(
          flow: flow,
          dateLabel: dateLabel,
          timeZoneId: timeZoneId,
        );
        return SingleChildScrollView(
          padding: EdgeInsets.all(tokens.space16),
          child: AppResponsiveFrame(
            child: LayoutBuilder(
              builder: (context, constraints) {
                if (constraints.maxWidth < 600) {
                  return Column(
                    crossAxisAlignment: CrossAxisAlignment.stretch,
                    children: [
                      slotSection,
                      SizedBox(height: tokens.space24),
                      summary,
                    ],
                  );
                }
                return Row(
                  crossAxisAlignment: CrossAxisAlignment.start,
                  children: [
                    Expanded(flex: 3, child: slotSection),
                    SizedBox(width: tokens.space24),
                    Expanded(flex: 2, child: summary),
                  ],
                );
              },
            ),
          ),
        );
      },
    );
  }
}

class _ReviewStep extends ConsumerWidget {
  const _ReviewStep({required this.flow});

  final BookingFlowState flow;

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final theme = Theme.of(context);
    final tokens = context.tokens;
    final timeZone = ref.watch(clinicTimeZoneProvider).value;
    final slot = flow.slot!;
    final dateLabel = timeZone == null
        ? slot.localDate
        : ClinicTime.longDate(ClinicTime.atLocalDate(slot.localDate, timeZone));
    return SingleChildScrollView(
      padding: EdgeInsets.all(tokens.space16),
      child: AppResponsiveFrame(
        maxWidth: tokens.formMaxWidth,
        child: Column(
          crossAxisAlignment: CrossAxisAlignment.stretch,
          children: [
            Text('Review your request', style: theme.textTheme.titleLarge),
            SizedBox(height: tokens.space16),
            AppCard(
              child: Column(
                crossAxisAlignment: CrossAxisAlignment.start,
                children: [
                  _DetailRow(label: 'Doctor', value: flow.doctor!.fullName),
                  _DetailRow(label: 'Service', value: flow.service!.name),
                  _DetailRow(label: 'Date', value: dateLabel),
                  _DetailRow(label: 'Time', value: slot.startLabel),
                  _DetailRow(
                    label: 'Duration',
                    value: '${flow.service!.durationMinutes} minutes',
                  ),
                  _DetailRow(
                    label: 'Price',
                    value: 'R ${flow.service!.price.toStringAsFixed(2)}',
                    last: true,
                  ),
                ],
              ),
            ),
            if (timeZone != null) ...[
              SizedBox(height: tokens.space8),
              Text(
                ClinicTime.timeZoneName(timeZone),
                style: theme.textTheme.bodySmall,
              ),
            ],
            SizedBox(height: tokens.space16),
            TextField(
              enabled: !flow.isSubmitting,
              maxLines: 4,
              maxLength: 2000,
              decoration: const InputDecoration(
                labelText: 'Notes for the clinic (optional)',
                hintText: 'Anything the doctor should know',
              ),
              onChanged: (value) =>
                  ref.read(bookingFlowProvider.notifier).setNotes(value),
            ),
            if (flow.error != null) ...[
              SizedBox(height: tokens.space8),
              AppErrorBanner(message: flow.error!),
            ],
            SizedBox(height: tokens.space24),
            AppButton(
              label: 'Request appointment',
              onPressed: flow.isSubmitting
                  ? null
                  : () => ref.read(bookingFlowProvider.notifier).submit(),
              isLoading: flow.isSubmitting,
              expand: true,
            ),
            SizedBox(height: tokens.space12),
            Text(
              'The clinic will confirm your appointment. The request is not '
              'confirmed yet.',
              textAlign: TextAlign.center,
              style: theme.textTheme.bodySmall,
            ),
          ],
        ),
      ),
    );
  }
}

class _DetailRow extends StatelessWidget {
  const _DetailRow({
    required this.label,
    required this.value,
    this.last = false,
  });

  final String label;
  final String value;
  final bool last;

  @override
  Widget build(BuildContext context) {
    final theme = Theme.of(context);
    final tokens = context.tokens;
    return Padding(
      padding: EdgeInsets.only(bottom: last ? 0 : tokens.space12),
      child: Row(
        crossAxisAlignment: CrossAxisAlignment.start,
        children: [
          SizedBox(
            width: 92,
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

class _BookingSummary extends StatelessWidget {
  const _BookingSummary({required this.flow, this.dateLabel, this.timeZoneId});

  final BookingFlowState flow;
  final String? dateLabel;
  final String? timeZoneId;

  @override
  Widget build(BuildContext context) {
    final theme = Theme.of(context);
    final tokens = context.tokens;
    return AppCard(
      child: Column(
        crossAxisAlignment: CrossAxisAlignment.start,
        children: [
          Text('Booking summary', style: theme.textTheme.titleMedium),
          SizedBox(height: tokens.space16),
          _DetailRow(label: 'Doctor', value: flow.doctor!.fullName),
          _DetailRow(label: 'Service', value: flow.service!.name),
          if (dateLabel != null) _DetailRow(label: 'Date', value: dateLabel!),
          if (timeZoneId != null)
            Text(
              ClinicTime.timeZoneName(timeZoneId!),
              style: theme.textTheme.bodySmall,
            ),
        ],
      ),
    );
  }
}

class _ReceiptStep extends ConsumerWidget {
  const _ReceiptStep({required this.flow});

  final BookingFlowState flow;

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final theme = Theme.of(context);
    final tokens = context.tokens;
    final booking = flow.receipt;
    final timeZone = ref.watch(clinicTimeZoneProvider).value;
    if (booking == null) {
      return const SizedBox.shrink();
    }
    final dateLabel = timeZone == null
        ? ''
        : ClinicTime.dateTime(
            ClinicTime.fromUtc(booking.startDateTimeUtc, timeZone),
          );
    return SingleChildScrollView(
      padding: EdgeInsets.all(tokens.space16),
      child: AppResponsiveFrame(
        maxWidth: tokens.formMaxWidth,
        child: Column(
          crossAxisAlignment: CrossAxisAlignment.stretch,
          children: [
            AppCard(
              color: theme.colorScheme.primaryContainer,
              child: Column(
                children: [
                  Icon(
                    Icons.check_circle_outline,
                    size: tokens.iconLarge,
                    color: theme.colorScheme.onPrimaryContainer,
                  ),
                  SizedBox(height: tokens.space16),
                  Text(
                    'Request sent',
                    style: theme.textTheme.headlineMedium?.copyWith(
                      color: theme.colorScheme.onPrimaryContainer,
                    ),
                  ),
                  SizedBox(height: tokens.space8),
                  Text(
                    'The clinic will confirm your appointment.',
                    textAlign: TextAlign.center,
                    style: theme.textTheme.bodyMedium?.copyWith(
                      color: theme.colorScheme.onPrimaryContainer,
                    ),
                  ),
                  SizedBox(height: tokens.space16),
                  BookingStatusBadge(booking: booking),
                ],
              ),
            ),
            SizedBox(height: tokens.space24),
            AppCard(
              child: Column(
                crossAxisAlignment: CrossAxisAlignment.start,
                children: [
                  _DetailRow(label: 'Doctor', value: flow.doctor!.fullName),
                  _DetailRow(label: 'Service', value: flow.service!.name),
                  if (dateLabel.isNotEmpty)
                    _DetailRow(label: 'When', value: dateLabel),
                  _DetailRow(
                    label: 'Price',
                    value: 'R ${booking.priceAtBooking.toStringAsFixed(2)}',
                    last: true,
                  ),
                ],
              ),
            ),
            if (timeZone != null) ...[
              SizedBox(height: tokens.space8),
              Text(
                ClinicTime.timeZoneName(timeZone),
                style: theme.textTheme.bodySmall,
              ),
            ],
            SizedBox(height: tokens.space24),
            AppButton(
              label: 'View my appointments',
              onPressed: () {
                ref.read(bookingFlowProvider.notifier).reset();
                context.go(AppRoutes.patientAppointments);
              },
              expand: true,
            ),
            SizedBox(height: tokens.space12),
            AppButton(
              label: 'Done',
              variant: AppButtonVariant.secondary,
              onPressed: () {
                ref.read(bookingFlowProvider.notifier).reset();
                context.go(AppRoutes.patientHome);
              },
              expand: true,
            ),
          ],
        ),
      ),
    );
  }
}
