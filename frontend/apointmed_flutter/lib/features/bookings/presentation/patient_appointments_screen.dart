import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';

import '../../../app/router/app_routes.dart';
import '../../../app/theme/app_tokens.dart';
import '../../../core/errors/api_exception.dart';
import '../../../core/widgets/app_button.dart';
import '../../../core/widgets/app_responsive_frame.dart';
import '../../../core/widgets/app_state_widgets.dart';
import '../../clinic/data/clinic_directory_provider.dart';
import '../../clinic/data/clinic_providers.dart';
import '../data/booking_providers.dart';
import '../domain/booking.dart';
import 'widgets/appointment_card.dart';

class PatientAppointmentsScreen extends StatelessWidget {
  const PatientAppointmentsScreen({super.key});

  @override
  Widget build(BuildContext context) {
    return const DefaultTabController(
      length: 2,
      child: Column(
        children: [
          TabBar(
            tabs: [
              Tab(text: 'Upcoming'),
              Tab(text: 'Past'),
            ],
          ),
          Expanded(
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

class _BookingsTab extends ConsumerWidget {
  const _BookingsTab({required this.scope});

  final BookingScope scope;

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final tokens = context.tokens;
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

    return ListView.separated(
      padding: EdgeInsets.all(tokens.space16),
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
