import '../../../core/network/api_client.dart';
import '../../../core/network/json_utils.dart';
import '../domain/privacy_request.dart';

class PrivacyRepository {
  PrivacyRepository(this._client);

  final ApiClient _client;

  Future<List<PrivacyRequestItem>> listMine() {
    return _client.get<List<PrivacyRequestItem>>(
      '/api/privacy/requests',
      decoder: (data) =>
          decodeMapList(data)
              .map(PrivacyRequestItem.fromJson)
              .toList(growable: false),
    );
  }

  Future<PrivacyRequestItem> submit(PrivacyRequestType type) {
    return _client.post<PrivacyRequestItem>(
      '/api/privacy/requests',
      data: {'type': type.apiValue},
      decoder: (data) => PrivacyRequestItem.fromJson(decodeMap(data)),
    );
  }

  Future<List<AdminPrivacyRequestItem>> listAdmin() {
    // shortcut: first 100 requests only; add paging when the queue can exceed 100.
    return _client.get<List<AdminPrivacyRequestItem>>(
      '/api/admin/privacy-requests',
      queryParameters: {'pageSize': 100},
      decoder: (data) =>
          decodeMapList(decodeMap(data)['items'])
              .map(AdminPrivacyRequestItem.fromJson)
              .toList(growable: false),
    );
  }

  Future<AdminPrivacyRequestItem> resolve({
    required String id,
    required PrivacyRequestStatus status,
    String? resolution,
  }) {
    return _client.put<AdminPrivacyRequestItem>(
      '/api/admin/privacy-requests/$id',
      data: {
        'status': status.apiValue,
        'resolution': resolution?.trim().isEmpty ?? true
            ? null
            : resolution!.trim(),
      },
      decoder: (data) => AdminPrivacyRequestItem.fromJson(decodeMap(data)),
    );
  }
}
