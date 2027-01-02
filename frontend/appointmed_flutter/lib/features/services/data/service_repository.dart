import '../../../core/network/api_client.dart';
import '../../../core/network/json_utils.dart';
import '../../../core/network/paged_result.dart';
import '../domain/clinic_service.dart';

class ServiceRepository {
  ServiceRepository(this._client);

  final ApiClient _client;

  Future<List<ClinicService>> search({int pageSize = 100}) async {
    final result = await _client.get<PagedResult<ClinicService>>(
      '/api/services',
      queryParameters: {'pageSize': pageSize},
      decoder: (data) => PagedResult.fromJson(data, ClinicService.fromJson),
    );
    return result.items;
  }

  Future<ClinicService> create({
    required String name,
    String? description,
    required int durationMinutes,
    required double price,
    required List<String> requiredResourceTypeIds,
    required List<String> doctorIds,
  }) {
    return _client.post<ClinicService>(
      '/api/services',
      data: {
        'name': name.trim(),
        'description': _blankToNull(description),
        'durationMinutes': durationMinutes,
        'price': price,
        'requiredResourceTypeIds': requiredResourceTypeIds,
        'doctorIds': doctorIds,
      },
      decoder: (data) => ClinicService.fromJson(decodeMap(data)),
    );
  }

  String? _blankToNull(String? value) {
    final trimmed = value?.trim();
    return trimmed == null || trimmed.isEmpty ? null : trimmed;
  }
}
