class AvailabilityDates {
  const AvailabilityDates({
    required this.doctorId,
    required this.serviceId,
    required this.from,
    required this.to,
    required this.timeZoneId,
    required this.dates,
  });

  final String doctorId;
  final String serviceId;
  final String from;
  final String to;
  final String timeZoneId;
  final List<AvailableDate> dates;

  factory AvailabilityDates.fromJson(Map<String, dynamic> json) {
    return AvailabilityDates(
      doctorId: json['doctorId'] as String? ?? '',
      serviceId: json['serviceId'] as String? ?? '',
      from: json['from'] as String? ?? '',
      to: json['to'] as String? ?? '',
      timeZoneId: json['timeZoneId'] as String? ?? '',
      dates: (json['dates'] as List? ?? const [])
          .whereType<Map>()
          .map(
            (item) => AvailableDate.fromJson(Map<String, dynamic>.from(item)),
          )
          .toList(growable: false),
    );
  }
}

class AvailableDate {
  const AvailableDate({required this.date, required this.availableSlotCount});

  final String date;
  final int availableSlotCount;

  factory AvailableDate.fromJson(Map<String, dynamic> json) {
    return AvailableDate(
      date: json['date'] as String? ?? '',
      availableSlotCount: json['availableSlotCount'] as int? ?? 0,
    );
  }
}

class AvailabilitySlots {
  const AvailabilitySlots({
    required this.doctorId,
    required this.serviceId,
    required this.date,
    required this.timeZoneId,
    required this.durationMinutes,
    required this.slots,
  });

  final String doctorId;
  final String serviceId;
  final String date;
  final String timeZoneId;
  final int durationMinutes;
  final List<AvailableSlot> slots;

  factory AvailabilitySlots.fromJson(Map<String, dynamic> json) {
    return AvailabilitySlots(
      doctorId: json['doctorId'] as String? ?? '',
      serviceId: json['serviceId'] as String? ?? '',
      date: json['date'] as String? ?? '',
      timeZoneId: json['timeZoneId'] as String? ?? '',
      durationMinutes: json['durationMinutes'] as int? ?? 0,
      slots: (json['slots'] as List? ?? const [])
          .whereType<Map>()
          .map(
            (item) => AvailableSlot.fromJson(Map<String, dynamic>.from(item)),
          )
          .toList(growable: false),
    );
  }
}

class AvailableSlot {
  const AvailableSlot({
    required this.startDateTimeUtc,
    required this.endDateTimeUtc,
    required this.localDate,
    required this.localStartTime,
    required this.localEndTime,
    required this.durationMinutes,
  });

  final DateTime startDateTimeUtc;
  final DateTime endDateTimeUtc;
  final String localDate;
  final String localStartTime;
  final String localEndTime;
  final int durationMinutes;

  /// `HH:mm` for display.
  String get startLabel {
    final parts = localStartTime.split(':');
    return parts.length >= 2 ? '${parts[0]}:${parts[1]}' : localStartTime;
  }

  factory AvailableSlot.fromJson(Map<String, dynamic> json) {
    return AvailableSlot(
      startDateTimeUtc: DateTime.parse(json['startDateTimeUtc'] as String)
          .toUtc(),
      endDateTimeUtc: DateTime.parse(json['endDateTimeUtc'] as String).toUtc(),
      localDate: json['localDate'] as String? ?? '',
      localStartTime: json['localStartTime'] as String? ?? '',
      localEndTime: json['localEndTime'] as String? ?? '',
      durationMinutes: json['durationMinutes'] as int? ?? 0,
    );
  }
}

class WorkingHour {
  const WorkingHour({
    required this.id,
    required this.doctorId,
    required this.dayOfWeek,
    required this.startTime,
    required this.endTime,
    required this.isActive,
  });

  final String id;
  final String doctorId;
  final String dayOfWeek;
  final String startTime;
  final String endTime;
  final bool isActive;

  factory WorkingHour.fromJson(Map<String, dynamic> json) {
    return WorkingHour(
      id: json['id'] as String,
      doctorId: json['doctorId'] as String? ?? '',
      dayOfWeek: json['dayOfWeek'] as String? ?? '',
      startTime: json['startTime'] as String? ?? '',
      endTime: json['endTime'] as String? ?? '',
      isActive: json['isActive'] as bool? ?? true,
    );
  }
}
