DateTime? _parseUtc(dynamic value) {
  if (value is! String || value.isEmpty) {
    return null;
  }
  return DateTime.tryParse(value)?.toUtc();
}

class AdminUser {
  const AdminUser({
    required this.id,
    required this.email,
    required this.firstName,
    required this.lastName,
    required this.isActive,
    required this.roles,
    this.phoneNumber,
    this.lastLoginAtUtc,
  });

  final String id;
  final String email;
  final String firstName;
  final String lastName;
  final String? phoneNumber;
  final bool isActive;
  final List<String> roles;
  final DateTime? lastLoginAtUtc;

  String get fullName => '$firstName $lastName'.trim();

  bool get isAdministrator => roles.contains('Administrator');

  factory AdminUser.fromJson(Map<String, dynamic> json) {
    return AdminUser(
      id: json['id'] as String,
      email: json['email'] as String? ?? '',
      firstName: json['firstName'] as String? ?? '',
      lastName: json['lastName'] as String? ?? '',
      phoneNumber: json['phoneNumber'] as String?,
      isActive: json['isActive'] as bool? ?? true,
      roles: (json['roles'] as List? ?? const []).whereType<String>().toList(
        growable: false,
      ),
      lastLoginAtUtc: _parseUtc(json['lastLoginAtUtc']),
    );
  }
}

class AdminPermission {
  const AdminPermission({required this.name, required this.description});

  final String name;
  final String description;

  factory AdminPermission.fromJson(Map<String, dynamic> json) {
    return AdminPermission(
      name: json['name'] as String,
      description: json['description'] as String? ?? '',
    );
  }
}

class AdminRole {
  const AdminRole({
    required this.id,
    required this.name,
    required this.permissions,
  });

  final String id;
  final String name;
  final List<AdminPermission> permissions;

  factory AdminRole.fromJson(Map<String, dynamic> json) {
    return AdminRole(
      id: json['id'] as String,
      name: json['name'] as String? ?? '',
      permissions: (json['permissions'] as List? ?? const [])
          .whereType<Map>()
          .map(
            (item) => AdminPermission.fromJson(Map<String, dynamic>.from(item)),
          )
          .toList(growable: false),
    );
  }
}

class BookingPolicy {
  const BookingPolicy({
    required this.clinicTimeZoneId,
    required this.pendingHoldHours,
    required this.pendingExpiryBeforeAppointmentMinutes,
    required this.patientCancellationCutoffHours,
    required this.minimumBookingNoticeMinutes,
    required this.bookingWindowDays,
    required this.slotIntervalMinutes,
  });

  final String clinicTimeZoneId;
  final int pendingHoldHours;
  final int pendingExpiryBeforeAppointmentMinutes;
  final int patientCancellationCutoffHours;
  final int minimumBookingNoticeMinutes;
  final int bookingWindowDays;
  final int slotIntervalMinutes;

  factory BookingPolicy.fromJson(Map<String, dynamic> json) {
    return BookingPolicy(
      clinicTimeZoneId: json['clinicTimeZoneId'] as String? ?? '',
      pendingHoldHours: json['pendingHoldHours'] as int? ?? 24,
      pendingExpiryBeforeAppointmentMinutes:
          json['pendingExpiryBeforeAppointmentMinutes'] as int? ?? 120,
      patientCancellationCutoffHours:
          json['patientCancellationCutoffHours'] as int? ?? 24,
      minimumBookingNoticeMinutes:
          json['minimumBookingNoticeMinutes'] as int? ?? 120,
      bookingWindowDays: json['bookingWindowDays'] as int? ?? 60,
      slotIntervalMinutes: json['slotIntervalMinutes'] as int? ?? 15,
    );
  }
}

class ClinicHoliday {
  const ClinicHoliday({
    required this.id,
    required this.date,
    required this.name,
    required this.isActive,
  });

  final String id;
  final String date;
  final String name;
  final bool isActive;

  factory ClinicHoliday.fromJson(Map<String, dynamic> json) {
    return ClinicHoliday(
      id: json['id'] as String,
      date: json['date'] as String? ?? '',
      name: json['name'] as String? ?? '',
      isActive: json['isActive'] as bool? ?? true,
    );
  }
}

class DoctorBlockedPeriod {
  const DoctorBlockedPeriod({
    required this.id,
    required this.doctorId,
    required this.startDateTimeUtc,
    required this.endDateTimeUtc,
    required this.reason,
    required this.isActive,
  });

  final String id;
  final String doctorId;
  final DateTime startDateTimeUtc;
  final DateTime endDateTimeUtc;
  final String reason;
  final bool isActive;

  factory DoctorBlockedPeriod.fromJson(Map<String, dynamic> json) {
    return DoctorBlockedPeriod(
      id: json['id'] as String,
      doctorId: json['doctorId'] as String? ?? '',
      startDateTimeUtc: DateTime.parse(json['startDateTimeUtc'] as String)
          .toUtc(),
      endDateTimeUtc: DateTime.parse(json['endDateTimeUtc'] as String).toUtc(),
      reason: json['reason'] as String? ?? '',
      isActive: json['isActive'] as bool? ?? true,
    );
  }
}

class DoctorScheduleException {
  const DoctorScheduleException({
    required this.id,
    required this.doctorId,
    required this.date,
    required this.isAvailable,
    required this.startTime,
    required this.endTime,
    required this.reason,
  });

  final String id;
  final String doctorId;
  final String date;
  final bool isAvailable;
  final String? startTime;
  final String? endTime;
  final String? reason;

  factory DoctorScheduleException.fromJson(Map<String, dynamic> json) {
    return DoctorScheduleException(
      id: json['id'] as String,
      doctorId: json['doctorId'] as String? ?? '',
      date: json['date'] as String? ?? '',
      isAvailable: json['isAvailable'] as bool? ?? false,
      startTime: json['startTime'] as String?,
      endTime: json['endTime'] as String?,
      reason: json['reason'] as String?,
    );
  }
}

class AdminReport {
  const AdminReport({
    required this.from,
    required this.to,
    required this.timeZoneId,
    required this.totalBookings,
    required this.bookingsByStatus,
    required this.bookingsByDoctor,
    required this.bookingsByService,
    required this.cancellationRate,
    required this.noShowRate,
    required this.utilisationRate,
  });

  final String from;
  final String to;
  final String timeZoneId;
  final int totalBookings;
  final List<ReportStatusCount> bookingsByStatus;
  final List<ReportDoctorRow> bookingsByDoctor;
  final List<ReportServiceRow> bookingsByService;
  final double? cancellationRate;
  final double? noShowRate;
  final double? utilisationRate;

  factory AdminReport.fromJson(Map<String, dynamic> json) {
    return AdminReport(
      from: json['from'] as String? ?? '',
      to: json['to'] as String? ?? '',
      timeZoneId: json['timeZoneId'] as String? ?? '',
      totalBookings: json['totalBookings'] as int? ?? 0,
      bookingsByStatus: _parseMapList(
        json['bookingsByStatus'],
        ReportStatusCount.fromJson,
      ),
      bookingsByDoctor: _parseMapList(
        json['bookingsByDoctor'],
        ReportDoctorRow.fromJson,
      ),
      bookingsByService: _parseMapList(
        json['bookingsByService'],
        ReportServiceRow.fromJson,
      ),
      cancellationRate: _parseRate(json['cancellationRate']),
      noShowRate: _parseRate(json['noShowRate']),
      utilisationRate: _parseRate(json['utilisationRate']),
    );
  }
}

class ReportStatusCount {
  const ReportStatusCount({required this.status, required this.count});

  final String status;
  final int count;

  factory ReportStatusCount.fromJson(Map<String, dynamic> json) {
    return ReportStatusCount(
      status: json['status'] as String? ?? '',
      count: json['count'] as int? ?? 0,
    );
  }
}

class ReportDoctorRow {
  const ReportDoctorRow({
    required this.doctorId,
    required this.doctorName,
    required this.totalBookings,
    required this.utilisationRate,
  });

  final String doctorId;
  final String doctorName;
  final int totalBookings;
  final double? utilisationRate;

  factory ReportDoctorRow.fromJson(Map<String, dynamic> json) {
    return ReportDoctorRow(
      doctorId: json['doctorId'] as String? ?? '',
      doctorName: json['doctorName'] as String? ?? '',
      totalBookings: json['totalBookings'] as int? ?? 0,
      utilisationRate: _parseRate(json['utilisationRate']),
    );
  }
}

class ReportServiceRow {
  const ReportServiceRow({
    required this.serviceId,
    required this.serviceName,
    required this.totalBookings,
  });

  final String serviceId;
  final String serviceName;
  final int totalBookings;

  factory ReportServiceRow.fromJson(Map<String, dynamic> json) {
    return ReportServiceRow(
      serviceId: json['serviceId'] as String? ?? '',
      serviceName: json['serviceName'] as String? ?? '',
      totalBookings: json['totalBookings'] as int? ?? 0,
    );
  }
}

double? _parseRate(dynamic value) {
  return value is num ? value.toDouble() : null;
}

List<T> _parseMapList<T>(
  dynamic value,
  T Function(Map<String, dynamic>) parser,
) {
  return (value as List? ?? const [])
      .whereType<Map>()
      .map((item) => parser(Map<String, dynamic>.from(item)))
      .toList(growable: false);
}
