import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../data/booking_providers.dart';
import '../domain/booking.dart';

final bookingActionsProvider = Provider<BookingActions>(BookingActions.new);

/// Runs booking commands and refreshes the lists that depend on them.
class BookingActions {
  BookingActions(this._ref);

  final Ref _ref;

  Future<Booking> cancel(String id, {CancellationReason? reason}) async {
    final booking = await _ref
        .read(bookingRepositoryProvider)
        .cancel(id, reason: reason);
    _ref.invalidate(bookingProvider(id));
    _refresh();
    return booking;
  }

  Future<Booking> confirm(String id) =>
      _run(() => _ref.read(bookingRepositoryProvider).confirm(id));

  Future<Booking> complete(String id) =>
      _run(() => _ref.read(bookingRepositoryProvider).complete(id));

  Future<Booking> markNoShow(String id) =>
      _run(() => _ref.read(bookingRepositoryProvider).markNoShow(id));

  Future<Booking> reschedule({
    required String id,
    required DateTime startDateTimeUtc,
  }) async {
    final booking = await _ref
        .read(bookingRepositoryProvider)
        .update(id: id, startDateTimeUtc: startDateTimeUtc);
    _ref.invalidate(bookingProvider(id));
    _refresh();
    return booking;
  }

  Future<Booking> _run(Future<Booking> Function() action) async {
    final booking = await action();
    _ref.invalidate(bookingProvider(booking.id));
    _refresh();
    return booking;
  }

  void _refresh() {
    _ref.invalidate(patientUpcomingBookingsProvider);
    _ref.invalidate(patientPastBookingsProvider);
    _ref.invalidate(patientHistoryBookingsProvider);
    _ref.invalidate(doctorTodayScheduleProvider);
    _ref.invalidate(adminBookingsProvider);
  }
}
