import '../../../core/network/api_client.dart';
import '../../../core/network/json_utils.dart';
import '../../../core/network/paged_result.dart';
import '../domain/administration_models.dart';

class AdministrationRepository {
  AdministrationRepository(this._client);

  final ApiClient _client;

  Future<List<AdminUser>> listUsers({int pageSize = 100}) async {
    final result = await _client.get<PagedResult<AdminUser>>(
      '/api/users',
      queryParameters: {'pageSize': pageSize},
      decoder: (data) => PagedResult.fromJson(data, AdminUser.fromJson),
    );
    return result.items;
  }

  Future<AdminUser> createAdministrator({
    required String email,
    required String password,
    required String firstName,
    required String lastName,
    String? phoneNumber,
  }) {
    return _client.post<AdminUser>(
      '/api/users',
      data: {
        'email': email.trim(),
        'password': password,
        'firstName': firstName.trim(),
        'lastName': lastName.trim(),
        'phoneNumber': _blankToNull(phoneNumber),
      },
      decoder: (data) => AdminUser.fromJson(decodeMap(data)),
    );
  }

  Future<AdminUser> updateUser({
    required String id,
    required String email,
    required String firstName,
    required String lastName,
    String? phoneNumber,
    required bool isActive,
  }) {
    return _client.put<AdminUser>(
      '/api/users/$id',
      data: {
        'email': email.trim(),
        'firstName': firstName.trim(),
        'lastName': lastName.trim(),
        'phoneNumber': _blankToNull(phoneNumber),
        'isActive': isActive,
      },
      decoder: (data) => AdminUser.fromJson(decodeMap(data)),
    );
  }

  Future<List<AdminRole>> listRoles() async {
    final list = await _client.get<List<Map<String, dynamic>>>(
      '/api/roles',
      decoder: decodeMapList,
    );
    return list.map(AdminRole.fromJson).toList(growable: false);
  }

  Future<List<AdminPermission>> listPermissions() async {
    final list = await _client.get<List<Map<String, dynamic>>>(
      '/api/permissions',
      decoder: decodeMapList,
    );
    return list.map(AdminPermission.fromJson).toList(growable: false);
  }

  Future<AdminRole> updateRolePermissions({
    required String roleId,
    required List<String> permissions,
  }) {
    return _client.put<AdminRole>(
      '/api/roles/$roleId/permissions',
      data: {'permissions': permissions},
      decoder: (data) => AdminRole.fromJson(decodeMap(data)),
    );
  }

  Future<BookingPolicy> getBookingPolicy() {
    return _client.get<BookingPolicy>(
      '/api/booking-policy',
      decoder: (data) => BookingPolicy.fromJson(decodeMap(data)),
    );
  }

  Future<BookingPolicy> updateBookingPolicy(BookingPolicy policy) {
    return _client.put<BookingPolicy>(
      '/api/booking-policy',
      data: {
        'clinicTimeZoneId': policy.clinicTimeZoneId.trim(),
        'pendingHoldHours': policy.pendingHoldHours,
        'pendingExpiryBeforeAppointmentMinutes':
            policy.pendingExpiryBeforeAppointmentMinutes,
        'patientCancellationCutoffHours': policy.patientCancellationCutoffHours,
        'minimumBookingNoticeMinutes': policy.minimumBookingNoticeMinutes,
        'bookingWindowDays': policy.bookingWindowDays,
        'slotIntervalMinutes': policy.slotIntervalMinutes,
      },
      decoder: (data) => BookingPolicy.fromJson(decodeMap(data)),
    );
  }

  Future<List<ClinicHoliday>> listHolidays() async {
    final list = await _client.get<List<Map<String, dynamic>>>(
      '/api/holidays',
      decoder: decodeMapList,
    );
    return list.map(ClinicHoliday.fromJson).toList(growable: false);
  }

  Future<ClinicHoliday> createHoliday({
    required String date,
    required String name,
  }) {
    return _client.post<ClinicHoliday>(
      '/api/holidays',
      data: {'date': date, 'name': name.trim()},
      decoder: (data) => ClinicHoliday.fromJson(decodeMap(data)),
    );
  }

  Future<void> deactivateHoliday(String id) {
    return _client.delete<void>('/api/holidays/$id', decoder: (_) {});
  }

  Future<List<DoctorBlockedPeriod>> listBlockedPeriods(
    String doctorId, {
    bool? isActive,
  }) async {
    final list = await _client.get<List<Map<String, dynamic>>>(
      '/api/doctors/$doctorId/blocked-periods',
      queryParameters: {'isActive': ?isActive},
      decoder: decodeMapList,
    );
    return list.map(DoctorBlockedPeriod.fromJson).toList(growable: false);
  }

  Future<DoctorBlockedPeriod> createBlockedPeriod({
    required String doctorId,
    required DateTime startDateTimeUtc,
    required DateTime endDateTimeUtc,
    required String reason,
  }) {
    return _client.post<DoctorBlockedPeriod>(
      '/api/doctors/$doctorId/blocked-periods',
      data: {
        'startDateTimeUtc': startDateTimeUtc.toUtc().toIso8601String(),
        'endDateTimeUtc': endDateTimeUtc.toUtc().toIso8601String(),
        'reason': reason.trim(),
      },
      decoder: (data) => DoctorBlockedPeriod.fromJson(decodeMap(data)),
    );
  }

  Future<void> deactivateBlockedPeriod({
    required String doctorId,
    required String id,
  }) {
    return _client.delete<void>(
      '/api/doctors/$doctorId/blocked-periods/$id',
      decoder: (_) {},
    );
  }

  Future<List<DoctorScheduleException>> listScheduleExceptions(
    String doctorId,
  ) async {
    final list = await _client.get<List<Map<String, dynamic>>>(
      '/api/doctors/$doctorId/schedule-exceptions',
      decoder: decodeMapList,
    );
    return list.map(DoctorScheduleException.fromJson).toList(growable: false);
  }

  Future<DoctorScheduleException> createScheduleException({
    required String doctorId,
    required String date,
    required bool isAvailable,
    String? startTime,
    String? endTime,
    String? reason,
  }) {
    return _client.post<DoctorScheduleException>(
      '/api/doctors/$doctorId/schedule-exceptions',
      data: {
        'date': date,
        'isAvailable': isAvailable,
        'startTime': isAvailable ? _timeValue(startTime!) : null,
        'endTime': isAvailable ? _timeValue(endTime!) : null,
        'reason': _blankToNull(reason),
      },
      decoder: (data) => DoctorScheduleException.fromJson(decodeMap(data)),
    );
  }

  Future<void> deleteScheduleException({
    required String doctorId,
    required String id,
  }) {
    return _client.delete<void>(
      '/api/doctors/$doctorId/schedule-exceptions/$id',
      decoder: (_) {},
    );
  }

  Future<AdminReport> getReport({required String from, required String to}) {
    return _client.get<AdminReport>(
      '/api/admin/reports',
      queryParameters: {'from': from, 'to': to},
      decoder: (data) => AdminReport.fromJson(decodeMap(data)),
    );
  }

  String? _blankToNull(String? value) {
    final trimmed = value?.trim();
    return trimmed == null || trimmed.isEmpty ? null : trimmed;
  }

  String _timeValue(String value) {
    final trimmed = value.trim();
    return trimmed.length == 5 ? '$trimmed:00' : trimmed;
  }
}
