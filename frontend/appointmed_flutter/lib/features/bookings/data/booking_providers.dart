import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../../../core/utils/clinic_time.dart';
import '../../authentication/data/authentication_providers.dart';
import '../../clinic/data/clinic_providers.dart';
import '../domain/booking.dart';
import 'booking_repository.dart';

final bookingRepositoryProvider = Provider<BookingRepository>((ref) {
  return BookingRepository(ref.watch(authorizedApiClientProvider));
});

final patientUpcomingBookingsProvider = FutureProvider<List<Booking>>((ref) {
  return ref
      .watch(bookingRepositoryProvider)
      .listAll(scope: BookingScope.upcoming);
});

final patientPastBookingsProvider = FutureProvider<List<Booking>>((ref) {
  return ref.watch(bookingRepositoryProvider).listAll(scope: BookingScope.past);
});

final patientHistoryBookingsProvider = FutureProvider<List<Booking>>((ref) {
  return ref
      .watch(bookingRepositoryProvider)
      .listAll(scope: BookingScope.history);
});

final bookingProvider = FutureProvider.family<Booking, String>((ref, id) {
  return ref.watch(bookingRepositoryProvider).getById(id);
});

final adminBookingsProvider = FutureProvider<List<Booking>>((ref) {
  return ref.watch(bookingRepositoryProvider).listAll();
});

final doctorTodayScheduleProvider = FutureProvider<List<Booking>>((ref) async {
  final timeZoneId = await ref.watch(clinicTimeZoneProvider.future);
  final now = ClinicTime.now(timeZoneId);
  final from = ClinicTime.dateKey(now.subtract(const Duration(days: 1)));
  final to = ClinicTime.dateKey(now.add(const Duration(days: 1)));
  final bookings = await ref
      .watch(bookingRepositoryProvider)
      .listAll(scope: BookingScope.all, from: from, to: to);
  final filtered = bookings.where((booking) {
    final local = ClinicTime.fromUtc(booking.startDateTimeUtc, timeZoneId);
    return local.year == now.year &&
        local.month == now.month &&
        local.day == now.day;
  }).toList();
  filtered.sort((a, b) {
    final aPending = a.status == BookingStatus.pending ? 0 : 1;
    final bPending = b.status == BookingStatus.pending ? 0 : 1;
    final pendingOrder = aPending.compareTo(bPending);
    return pendingOrder != 0
        ? pendingOrder
        : a.startDateTimeUtc.compareTo(b.startDateTimeUtc);
  });
  return filtered;
});
