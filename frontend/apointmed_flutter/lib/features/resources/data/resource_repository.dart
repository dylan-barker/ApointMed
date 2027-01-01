import '../../../core/network/api_client.dart';
import '../../../core/network/json_utils.dart';
import '../../../core/network/paged_result.dart';
import '../domain/resource_models.dart';

class ResourceRepository {
  ResourceRepository(this._client);

  final ApiClient _client;

  Future<List<ResourceItem>> listResources({int pageSize = 100}) async {
    final result = await _client.get<PagedResult<ResourceItem>>(
      '/api/resources',
      queryParameters: {'pageSize': pageSize},
      decoder: (data) => PagedResult.fromJson(data, ResourceItem.fromJson),
    );
    return result.items;
  }

  Future<List<ResourceType>> listTypes({int pageSize = 100}) async {
    final result = await _client.get<PagedResult<ResourceType>>(
      '/api/resource-types',
      queryParameters: {'pageSize': pageSize},
      decoder: (data) => PagedResult.fromJson(data, ResourceType.fromJson),
    );
    return result.items;
  }

  Future<ResourceItem> createResource({
    required String resourceTypeId,
    required String name,
    required int capacity,
  }) {
    return _client.post<ResourceItem>(
      '/api/resources',
      data: {
        'resourceTypeId': resourceTypeId,
        'name': name.trim(),
        'capacity': capacity,
      },
      decoder: (data) => ResourceItem.fromJson(decodeMap(data)),
    );
  }

  Future<ResourceType> createType({required String name, String? description}) {
    final trimmed = description?.trim();
    return _client.post<ResourceType>(
      '/api/resource-types',
      data: {
        'name': name.trim(),
        'description': trimmed == null || trimmed.isEmpty ? null : trimmed,
      },
      decoder: (data) => ResourceType.fromJson(decodeMap(data)),
    );
  }
}
