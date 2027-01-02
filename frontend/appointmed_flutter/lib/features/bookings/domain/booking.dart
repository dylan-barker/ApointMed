import '../../../core/network/json_utils.dart';

enum BookingStatus {
  pending('Pending'),
  confirmed('Confirmed'),
  cancelled('Cancelled'),
  completed('Completed'),
  noShow('NoShow');

  const BookingStatus(this.apiValue);

  final String apiValue;

  static BookingStatus parse(String value) {
    return BookingStatus.values.firstWhere(
      (status) => status.apiValue.toLowerCase() == value.toLowerCase(),
      orElse: () => BookingStatus.pending,
    );
  }
}

enum CancellationReason {
  patientRequest('PatientRequest'),
  doctorRequest('DoctorRequest'),
  administratorRequest('AdministratorRequest'),
  expired('Expired'),
  other('Other');

  const CancellationReason(this.apiValue);

  final String apiValue;

  static CancellationReason? tryParse(String? value) {
    if (value == null) {
      return null;
    }
    for (final reason in CancellationReason.values) {
      if (reason.apiValue.toLowerCase() == value.toLowerCase()) {
        return reason;
      }
    }
    return null;
  }
}

enum BookingScope {
  all('/api/bookings'),
  upcoming('/api/bookings/upcoming'),
  past('/api/bookings/past'),
  history('/api/bookings/history');

  const BookingScope(this.path);

  final String path;
}

class Booking {
  const Booking({
    required this.id,
    required this.customerId,
    required this.doctorId,
    required this.serviceId,
    required this.startDateTimeUtc,
    required this.endDateTimeUtc,
    required this.status,
    required this.priceAtBooking,
    required this.doctorCapacityUnit,
    required this.createdAtUtc,
    required this.updatedAtUtc,
    required this.resources,
    this.notes,
    this.pendingExpiresAtUtc,
    this.cancellationReason,
    this.cancelledAtUtc,
  });

  final String id;
  final String customerId;
  final String doctorId;
  final String serviceId;
  final DateTime startDateTimeUtc;
  final DateTime endDateTimeUtc;
  final BookingStatus status;
  final String? notes;
  final double priceAtBooking;
  final int doctorCapacityUnit;
  final DateTime? pendingExpiresAtUtc;
  final CancellationReason? cancellationReason;
  final DateTime? cancelledAtUtc;
  final DateTime createdAtUtc;
  final DateTime updatedAtUtc;
  final List<BookingResource> resources;

  bool get isExpired =>
      status == BookingStatus.cancelled &&
      cancellationReason == CancellationReason.expired;

  bool get canCancel =>
      status == BookingStatus.pending || status == BookingStatus.confirmed;

  bool get canReschedule =>
      status == BookingStatus.pending || status == BookingStatus.confirmed;

  bool get canBeConfirmed => status == BookingStatus.pending;

  bool get canBeCompleted => status == BookingStatus.confirmed;

  bool get canBeMarkedNoShow => status == BookingStatus.confirmed;

  factory Booking.fromJson(Map<String, dynamic> json) {
    return Booking(
      id: json['id'] as String,
      customerId: json['customerId'] as String? ?? '',
      doctorId: json['doctorId'] as String? ?? '',
      serviceId: json['serviceId'] as String? ?? '',
      startDateTimeUtc: parseUtc(json['startDateTimeUtc'] as String),
      endDateTimeUtc: parseUtc(json['endDateTimeUtc'] as String),
      status: BookingStatus.parse(json['status'] as String? ?? 'Pending'),
      notes: parseTextOrNull(json['notes']),
      priceAtBooking: parseDouble(json['priceAtBooking'] ?? 0),
      doctorCapacityUnit: json['doctorCapacityUnit'] as int? ?? 1,
      pendingExpiresAtUtc: parseUtcOrNull(json['pendingExpiresAtUtc']),
      cancellationReason: CancellationReason.tryParse(
        json['cancellationReason'] as String?,
      ),
      cancelledAtUtc: parseUtcOrNull(json['cancelledAtUtc']),
      createdAtUtc: parseUtc(
        json['createdAtUtc'] as String? ?? '1970-01-01T00:00:00Z',
      ),
      updatedAtUtc: parseUtc(
        json['updatedAtUtc'] as String? ?? '1970-01-01T00:00:00Z',
      ),
      resources: (json['resources'] as List? ?? const [])
          .whereType<Map>()
          .map(
            (item) => BookingResource.fromJson(Map<String, dynamic>.from(item)),
          )
          .toList(growable: false),
    );
  }
}

class BookingResource {
  const BookingResource({
    required this.resourceId,
    required this.capacityUnit,
    required this.startDateTimeUtc,
    required this.endDateTimeUtc,
  });

  final String resourceId;
  final int capacityUnit;
  final DateTime startDateTimeUtc;
  final DateTime endDateTimeUtc;

  factory BookingResource.fromJson(Map<String, dynamic> json) {
    return BookingResource(
      resourceId: json['resourceId'] as String? ?? '',
      capacityUnit: json['capacityUnit'] as int? ?? 1,
      startDateTimeUtc: parseUtc(json['startDateTimeUtc'] as String),
      endDateTimeUtc: parseUtc(json['endDateTimeUtc'] as String),
    );
  }
}
