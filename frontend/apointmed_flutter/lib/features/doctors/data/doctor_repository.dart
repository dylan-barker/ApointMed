import '../../../core/network/api_client.dart';
import '../../../core/network/json_utils.dart';
import '../../../core/network/paged_result.dart';
import '../domain/doctor.dart';

class DoctorRepository {
  DoctorRepository(this._client);

  final ApiClient _client;

  Future<List<Doctor>> search({
    String? search,
    String? specialtyId,
    bool? isActive,
    int pageSize = 100,
  }) async {
    final result = await _client.get<PagedResult<Doctor>>(
      '/api/doctors',
      queryParameters: {
        if (search != null && search.trim().isNotEmpty) 'search': search.trim(),
        'specialtyId': ?specialtyId,
        'isActive': ?isActive,
        'pageSize': pageSize,
      },
      decoder: (data) => PagedResult.fromJson(data, Doctor.fromJson),
    );
    return result.items;
  }

  Future<Doctor> getById(String id) {
    return _client.get<Doctor>(
      '/api/doctors/$id',
      decoder: (data) => Doctor.fromJson(decodeMap(data)),
    );
  }

  Future<List<Specialty>> listSpecialties({int pageSize = 100}) async {
    final result = await _client.get<PagedResult<Specialty>>(
      '/api/specialties',
      queryParameters: {'pageSize': pageSize},
      decoder: (data) => PagedResult.fromJson(data, Specialty.fromJson),
    );
    return result.items;
  }

  Future<Doctor> createDoctor({
    required String email,
    required String password,
    required String firstName,
    required String lastName,
    String? phoneNumber,
    String? practiceNumber,
    String? bio,
    required int capacity,
    required List<String> specialtyIds,
    required List<String> serviceIds,
  }) {
    return _client.post<Doctor>(
      '/api/doctors',
      data: {
        'email': email.trim(),
        'password': password,
        'firstName': firstName.trim(),
        'lastName': lastName.trim(),
        'phoneNumber': _blankToNull(phoneNumber),
        'practiceNumber': _blankToNull(practiceNumber),
        'bio': _blankToNull(bio),
        'capacity': capacity,
        'specialtyIds': specialtyIds,
        'serviceIds': serviceIds,
      },
      decoder: (data) => Doctor.fromJson(decodeMap(data)),
    );
  }

  Future<Specialty> createSpecialty({
    required String name,
    String? description,
  }) {
    return _client.post<Specialty>(
      '/api/specialties',
      data: {'name': name.trim(), 'description': _blankToNull(description)},
      decoder: (data) => Specialty.fromJson(decodeMap(data)),
    );
  }

  String? _blankToNull(String? value) {
    final trimmed = value?.trim();
    return trimmed == null || trimmed.isEmpty ? null : trimmed;
  }
}
