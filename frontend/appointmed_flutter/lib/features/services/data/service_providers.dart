import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../../authentication/data/authentication_providers.dart';
import '../domain/clinic_service.dart';
import 'service_repository.dart';

final serviceRepositoryProvider = Provider<ServiceRepository>((ref) {
  return ServiceRepository(ref.watch(authorizedApiClientProvider));
});

final servicesProvider = FutureProvider<List<ClinicService>>((ref) {
  return ref.watch(serviceRepositoryProvider).search();
});
