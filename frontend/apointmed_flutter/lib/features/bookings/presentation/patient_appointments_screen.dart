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
import '../../clinic/data/clinic_directory_provider.dart';
import '../../clinic/data/clinic_providers.dart';
import '../../clinic/domain/clinic_directory.dart';
import '../data/booking_providers.dart';
import '../domain/booking.dart';
import 'widgets/appointment_calendar.dart';
import 'widgets/appointment_card.dart';
import 'widgets/status_badge.dart';

class PatientAppointmentsScreen extends StatelessWidget {
  const PatientAppointmentsScreen({super.key});

  @override
  Widget build(BuildContext context) {
    return DefaultTabController(
      length: 2,
      child: Column(
        children: [
          AppResponsiveFrame(
            child: TabBar(
              isScrollable: true,
              tabAlignment: TabAlignment.start,
              indicatorSize: TabBarIndicatorSize.label,
              dividerColor: Colors.transparent,
              tabs: const [
                Tab(text: 'Upcoming'),
                Tab(text: 'Past'),
              ],
            ),
          ),
          const Expanded(
            child: TabBarView(
              children: [
                _BookingsTab(scope: BookingScope.upcoming),
                _BookingsTab(scope: BookingScope.past),
              ],
            ),
          ),
        ],
      ),
    );
  }
}

class _BookingsTab extends ConsumerStatefulWidget {
  const _BookingsTab({required this.scope});

  final BookingScope scope;

  @override
  ConsumerState<_BookingsTab> createState() => _BookingsTabState();
}

class _BookingsTabState extends ConsumerState<_BookingsTab> {
  String? _selectedId;

  @override
  Widget build(BuildContext context) {
    final tokens = context.tokens;
    final scope = widget.scope;
    final provider = scope == BookingScope.upcoming
        ? patientUpcomingBookingsProvider
        : patientPastBookingsProvider;
    final bookings = ref.watch(provider);
    final timeZone = ref.watch(clinicTimeZoneProvider);
    final directory = ref.watch(clinicDirectoryProvider);
    final error = bookings.error ?? timeZone.error ?? directory.error;

    if (error != null) {
      return AppErrorState(
        message: error is ApiException
            ? error.message
            : "We couldn't load appointments. Try again.",
        onRetry: () {
          ref.invalidate(provider);
          ref.invalidate(clinicTimeZoneProvider);
          ref.invalidate(clinicDirectoryProvider);
        },
      );
    }
    if (!bookings.hasValue || !timeZone.hasValue || !directory.hasValue) {
      return const AppLoadingIndicator(label: 'Loading appointments');
    }
    final items = bookings.requireValue;
    final timeZoneId = timeZone.requireValue;
    final directoryValue = directory.requireValue;

    if (items.isEmpty) {
      return AppEmptyState(
        icon: Icons.event_available_outlined,
        title: scope == BookingScope.upcoming
            ? 'No upcoming appointments'
            : 'No past appointments yet',
        message: scope == BookingScope.upcoming
            ? 'Book an appointment when you are ready.'
            : 'Your past appointments and requests will appear here.',
        action: scope == BookingScope.upcoming
            ? AppButton(
                label: 'Book appointment',
                onPressed: () => context.push(AppRoutes.patientBook),
              )
            : null,
      );
    }

    if (scope == BookingScope.upcoming) {
      return _UpcomingCalendarView(
        items: items,
        timeZoneId: timeZoneId,
        directory: directoryValue,
      );
    }

    if (WindowSize.of(context) == WindowSize.desktop) {
      final selected = items.firstWhere(
        (booking) => booking.id == _selectedId,
        orElse: () => items.first,
      );
      return ListView(
        padding: EdgeInsets.symmetric(vertical: tokens.space16),
        children: [
          AppResponsiveFrame(
            child: Row(
              crossAxisAlignment: CrossAxisAlignment.start,
              children: [
                Expanded(
                  flex: 3,
                  child: _AppointmentsTable(
                    items: items,
                    selectedId: selected.id,
                    timeZoneId: timeZoneId,
                    directory: directoryValue,
                    onSelected: (booking) =>
                        setState(() => _selectedId = booking.id),
                  ),
                ),
                SizedBox(width: tokens.space24),
                Expanded(
                  flex: 2,
                  child: _AppointmentDetailsPanel(
                    booking: selected,
                    timeZoneId: timeZoneId,
                    directory: directoryValue,
                    onOpen: () =>
                        context.push(AppRoutes.patientAppointment(selected.id)),
                  ),
                ),
              ],
            ),
          ),
        ],
      );
    }

    return ListView.separated(
      padding: EdgeInsets.symmetric(vertical: tokens.space16),
      itemCount: items.length,
      separatorBuilder: (_, _) => SizedBox(height: tokens.space12),
      itemBuilder: (context, index) {
        final booking = items[index];
        return AppResponsiveFrame(
          child: AppointmentCard(
            booking: booking,
            timeZoneId: timeZoneId,
            doctorName: directoryValue.doctorName(booking.doctorId),
            serviceName: directoryValue.serviceName(booking.serviceId),
            onTap: () => context.push(AppRoutes.patientAppointment(booking.id)),
          ),
        );
      },
    );
  }
}

class _UpcomingCalendarView extends StatefulWidget {
  const _UpcomingCalendarView({
    required this.items,
    required this.timeZoneId,
    required this.directory,
  });

  final List<Booking> items;
  final String timeZoneId;
  final ClinicDirectory directory;

  @override
  State<_UpcomingCalendarView> createState() => _UpcomingCalendarViewState();
}

class _UpcomingCalendarViewState extends State<_UpcomingCalendarView> {
  late final String _initialDate;
  late String _selectedDate;

  @override
  void initState() {
    super.initState();
    final dates = [
      for (final booking in widget.items)
        ClinicTime.dateKey(
          ClinicTime.fromUtc(booking.startDateTimeUtc, widget.timeZoneId),
        ),
    ]..sort();
    _initialDate = dates.isEmpty
        ? ClinicTime.dateKey(ClinicTime.now(widget.timeZoneId))
        : dates.first;
    _selectedDate = _initialDate;
  }

  @override
  Widget build(BuildContext context) {
    final tokens = context.tokens;
    final bookingsByDate = <String, List<Booking>>{};
    for (final booking in widget.items) {
      final local = ClinicTime.fromUtc(
        booking.startDateTimeUtc,
        widget.timeZoneId,
      );
      bookingsByDate
          .putIfAbsent(ClinicTime.dateKey(local), () => [])
          .add(booking);
    }
    final counts = {
      for (final entry in bookingsByDate.entries) entry.key: entry.value.length,
    };
    final dayBookings = <Booking>[...?bookingsByDate[_selectedDate]]
      ..sort((a, b) => a.startDateTimeUtc.compareTo(b.startDateTimeUtc));
    final dateLabel = ClinicTime.longDate(
      ClinicTime.atLocalDate(_selectedDate, widget.timeZoneId),
    );

    return ListView(
      padding: EdgeInsets.symmetric(vertical: tokens.space16),
      children: [
        AppResponsiveFrame(
          child: LayoutBuilder(
            builder: (context, constraints) {
              final calendar = AppointmentCalendar(
                timeZoneId: widget.timeZoneId,
                initialDate: _initialDate,
                selectedDate: _selectedDate,
                appointmentCounts: counts,
                onSelected: (date) {
                  setState(() => _selectedDate = date);
                },
              );
              final dayPanel = _DayAppointments(
                dateLabel: dateLabel,
                bookings: dayBookings,
                timeZoneId: widget.timeZoneId,
                directory: widget.directory,
              );
              if (constraints.maxWidth < 900) {
                return Column(
                  crossAxisAlignment: CrossAxisAlignment.stretch,
                  children: [
                    calendar,
                    SizedBox(height: tokens.space24),
                    dayPanel,
                  ],
                );
              }
              return Row(
                crossAxisAlignment: CrossAxisAlignment.start,
                children: [
                  Expanded(flex: 4, child: calendar),
                  SizedBox(width: tokens.space24),
                  Expanded(flex: 5, child: dayPanel),
                ],
              );
            },
          ),
        ),
      ],
    );
  }
}

class _DayAppointments extends StatelessWidget {
  const _DayAppointments({
    required this.dateLabel,
    required this.bookings,
    required this.timeZoneId,
    required this.directory,
  });

  final String dateLabel;
  final List<Booking> bookings;
  final String timeZoneId;
  final ClinicDirectory directory;

  @override
  Widget build(BuildContext context) {
    final theme = Theme.of(context);
    final tokens = context.tokens;

    return Column(
      crossAxisAlignment: CrossAxisAlignment.stretch,
      children: [
        Text(dateLabel, style: theme.textTheme.titleLarge),
        SizedBox(height: tokens.space8),
        if (bookings.isEmpty)
          AppCard(
            child: Row(
              crossAxisAlignment: CrossAxisAlignment.start,
              children: [
                Icon(
                  Icons.event_available_outlined,
                  color: theme.colorScheme.secondary,
                ),
                SizedBox(width: tokens.space12),
                Expanded(
                  child: Column(
                    crossAxisAlignment: CrossAxisAlignment.start,
                    children: [
                      Text(
                        'No appointments on this day',
                        style: theme.textTheme.titleMedium,
                      ),
                      SizedBox(height: tokens.space4),
                      Text(
                        'Pick a day with a dot to see its appointments.',
                        style: theme.textTheme.bodySmall?.copyWith(
                          color: theme.colorScheme.onSurfaceVariant,
                        ),
                      ),
                    ],
                  ),
                ),
              ],
            ),
          )
        else ...[
          Text(
            '${bookings.length} '
            '${bookings.length == 1 ? 'appointment' : 'appointments'}',
            style: theme.textTheme.bodySmall?.copyWith(
              color: theme.colorScheme.onSurfaceVariant,
            ),
          ),
          SizedBox(height: tokens.space12),
          for (final booking in bookings)
            Padding(
              padding: EdgeInsets.only(bottom: tokens.space12),
              child: AppointmentCard(
                booking: booking,
                timeZoneId: timeZoneId,
                doctorName: directory.doctorName(booking.doctorId),
                serviceName: directory.serviceName(booking.serviceId),
                showDateBlock: false,
                onTap: () =>
                    context.push(AppRoutes.patientAppointment(booking.id)),
              ),
            ),
        ],
      ],
    );
  }
}

class _AppointmentsTable extends StatelessWidget {
  const _AppointmentsTable({
    required this.items,
    required this.selectedId,
    required this.timeZoneId,
    required this.directory,
    required this.onSelected,
  });

  final List<Booking> items;
  final String selectedId;
  final String timeZoneId;
  final ClinicDirectory directory;
  final ValueChanged<Booking> onSelected;

  @override
  Widget build(BuildContext context) {
    final tokens = context.tokens;
    return AppCard(
      padding: EdgeInsets.all(tokens.space8),
      child: SingleChildScrollView(
        scrollDirection: Axis.horizontal,
        child: DataTable(
          showCheckboxColumn: false,
          columnSpacing: tokens.space24,
          horizontalMargin: tokens.space8,
          columns: const [
            DataColumn(label: Text('Date')),
            DataColumn(label: Text('Time')),
            DataColumn(label: Text('Doctor')),
            DataColumn(label: Text('Service')),
            DataColumn(label: Text('Status')),
          ],
          rows: [
            for (final booking in items)
              DataRow(
                selected: booking.id == selectedId,
                onSelectChanged: (_) => onSelected(booking),
                cells: [
                  DataCell(
                    Text(
                      ClinicTime.date(
                        ClinicTime.fromUtc(
                          booking.startDateTimeUtc,
                          timeZoneId,
                        ),
                      ),
                    ),
                  ),
                  DataCell(
                    Text(
                      ClinicTime.time(
                        ClinicTime.fromUtc(
                          booking.startDateTimeUtc,
                          timeZoneId,
                        ),
                      ),
                    ),
                  ),
                  DataCell(Text(directory.doctorName(booking.doctorId))),
                  DataCell(Text(directory.serviceName(booking.serviceId))),
                  DataCell(BookingStatusBadge(booking: booking)),
                ],
              ),
          ],
        ),
      ),
    );
  }
}

class _AppointmentDetailsPanel extends StatelessWidget {
  const _AppointmentDetailsPanel({
    required this.booking,
    required this.timeZoneId,
    required this.directory,
    required this.onOpen,
  });

  final Booking booking;
  final String timeZoneId;
  final ClinicDirectory directory;
  final VoidCallback onOpen;

  @override
  Widget build(BuildContext context) {
    final theme = Theme.of(context);
    final tokens = context.tokens;
    final local = ClinicTime.fromUtc(booking.startDateTimeUtc, timeZoneId);
    return AppCard(
      child: Column(
        crossAxisAlignment: CrossAxisAlignment.start,
        children: [
          Text('Appointment details', style: theme.textTheme.titleLarge),
          SizedBox(height: tokens.space12),
          BookingStatusBadge(booking: booking),
          SizedBox(height: tokens.space16),
          _DetailLine(
            label: 'Doctor',
            value: directory.doctorName(booking.doctorId),
          ),
          _DetailLine(
            label: 'Service',
            value: directory.serviceName(booking.serviceId),
          ),
          _DetailLine(
            label: 'When',
            value: '${ClinicTime.longDate(local)}, ${ClinicTime.time(local)}',
          ),
          _DetailLine(
            label: 'Price',
            value: 'R ${booking.priceAtBooking.toStringAsFixed(2)}',
          ),
          if (booking.notes != null && booking.notes!.isNotEmpty)
            _DetailLine(label: 'Notes', value: booking.notes!),
          SizedBox(height: tokens.space16),
          AppButton(
            label: 'Open details',
            variant: AppButtonVariant.secondary,
            onPressed: onOpen,
            expand: true,
          ),
        ],
      ),
    );
  }
}

class _DetailLine extends StatelessWidget {
  const _DetailLine({required this.label, required this.value});

  final String label;
  final String value;

  @override
  Widget build(BuildContext context) {
    final theme = Theme.of(context);
    final tokens = context.tokens;
    return Padding(
      padding: EdgeInsets.only(bottom: tokens.space12),
      child: Column(
        crossAxisAlignment: CrossAxisAlignment.start,
        children: [
          Text(
            label,
            style: theme.textTheme.bodySmall?.copyWith(
              color: theme.colorScheme.onSurfaceVariant,
            ),
          ),
          SizedBox(height: tokens.space4),
          Text(value, style: theme.textTheme.bodyLarge),
        ],
      ),
    );
  }
}
