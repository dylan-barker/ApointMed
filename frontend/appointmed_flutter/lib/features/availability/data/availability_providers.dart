import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../../authentication/data/authentication_providers.dart';
import '../domain/availability_models.dart';
import 'availability_repository.dart';

final availabilityRepositoryProvider = Provider<AvailabilityRepository>((ref) {
  return AvailabilityRepository(ref.watch(authorizedApiClientProvider));
});

class AvailabilityQuery {
  const AvailabilityQuery({
    required this.doctorId,
    required this.serviceId,
    required this.from,
    required this.to,
  });

  final String doctorId;
  final String serviceId;
  final String from;
  final String to;

  @override
  bool operator ==(Object other) =>
      other is AvailabilityQuery &&
      other.doctorId == doctorId &&
      other.serviceId == serviceId &&
      other.from == from &&
      other.to == to;

  @override
  int get hashCode => Object.hash(doctorId, serviceId, from, to);
}

final availabilityDatesProvider =
    FutureProvider.family<AvailabilityDates, AvailabilityQuery>((ref, query) {
      return ref
          .watch(availabilityRepositoryProvider)
          .availableDates(
            doctorId: query.doctorId,
            serviceId: query.serviceId,
            from: query.from,
            to: query.to,
          );
    });

class SlotQuery {
  const SlotQuery({
    required this.doctorId,
    required this.serviceId,
    required this.date,
  });

  final String doctorId;
  final String serviceId;
  final String date;

  @override
  bool operator ==(Object other) =>
      other is SlotQuery &&
      other.doctorId == doctorId &&
      other.serviceId == serviceId &&
      other.date == date;

  @override
  int get hashCode => Object.hash(doctorId, serviceId, date);
}

final availabilitySlotsProvider =
    FutureProvider.family<AvailabilitySlots, SlotQuery>((ref, query) {
      return ref
          .watch(availabilityRepositoryProvider)
          .availableSlots(
            doctorId: query.doctorId,
            serviceId: query.serviceId,
            date: query.date,
          );
    });

final workingHoursProvider = FutureProvider.family<List<WorkingHour>, String>((
  ref,
  doctorId,
) {
  return ref.watch(availabilityRepositoryProvider).workingHours(doctorId);
});
