import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../../authentication/data/authentication_providers.dart';
import '../domain/resource_models.dart';
import 'resource_repository.dart';

final resourceRepositoryProvider = Provider<ResourceRepository>((ref) {
  return ResourceRepository(ref.watch(authorizedApiClientProvider));
});

final resourcesProvider = FutureProvider<List<ResourceItem>>((ref) {
  return ref.watch(resourceRepositoryProvider).listResources();
});

final resourceTypesProvider = FutureProvider<List<ResourceType>>((ref) {
  return ref.watch(resourceRepositoryProvider).listTypes();
});
