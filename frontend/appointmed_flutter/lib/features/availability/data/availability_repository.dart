import '../../../core/network/api_client.dart';
import '../../../core/network/json_utils.dart';
import '../domain/availability_models.dart';

class AvailabilityRepository {
  AvailabilityRepository(this._client);

  final ApiClient _client;

  Future<AvailabilityDates> availableDates({
    required String doctorId,
    required String serviceId,
    required String from,
    required String to,
  }) {
    return _client.get<AvailabilityDates>(
      '/api/availability/dates',
      queryParameters: {
        'doctorId': doctorId,
        'serviceId': serviceId,
        'from': from,
        'to': to,
      },
      decoder: (data) => AvailabilityDates.fromJson(decodeMap(data)),
    );
  }

  Future<AvailabilitySlots> availableSlots({
    required String doctorId,
    required String serviceId,
    required String date,
  }) {
    return _client.get<AvailabilitySlots>(
      '/api/availability/slots',
      queryParameters: {
        'doctorId': doctorId,
        'serviceId': serviceId,
        'date': date,
      },
      decoder: (data) => AvailabilitySlots.fromJson(decodeMap(data)),
    );
  }

  Future<List<WorkingHour>> workingHours(String doctorId) async {
    final list = await _client.get<List<Map<String, dynamic>>>(
      '/api/doctors/$doctorId/working-hours',
      decoder: decodeMapList,
    );
    return list.map(WorkingHour.fromJson).toList(growable: false);
  }

  Future<WorkingHour> createWorkingHour({
    required String doctorId,
    required String dayOfWeek,
    required String startTime,
    required String endTime,
  }) {
    return _client.post<WorkingHour>(
      '/api/doctors/$doctorId/working-hours',
      data: {
        'dayOfWeek': dayOfWeek,
        'startTime': _timeValue(startTime),
        'endTime': _timeValue(endTime),
      },
      decoder: (data) => WorkingHour.fromJson(decodeMap(data)),
    );
  }

  Future<void> deactivateWorkingHour({
    required String doctorId,
    required String id,
  }) {
    return _client.delete<void>(
      '/api/doctors/$doctorId/working-hours/$id',
      decoder: (_) {},
    );
  }

  String _timeValue(String value) {
    final trimmed = value.trim();
    return trimmed.length == 5 ? '$trimmed:00' : trimmed;
  }
}
