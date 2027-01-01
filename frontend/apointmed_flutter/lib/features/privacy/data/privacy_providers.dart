import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../../authentication/data/authentication_providers.dart';
import '../domain/privacy_request.dart';
import 'privacy_repository.dart';

final privacyRepositoryProvider = Provider<PrivacyRepository>((ref) {
  return PrivacyRepository(ref.watch(authorizedApiClientProvider));
});

final myPrivacyRequestsProvider = FutureProvider<List<PrivacyRequestItem>>(
  (ref) => ref.watch(privacyRepositoryProvider).listMine(),
);

final adminPrivacyRequestsProvider =
    FutureProvider<List<AdminPrivacyRequestItem>>(
      (ref) => ref.watch(privacyRepositoryProvider).listAdmin(),
    );
