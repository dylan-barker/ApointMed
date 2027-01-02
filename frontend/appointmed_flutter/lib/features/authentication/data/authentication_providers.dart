import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:flutter/foundation.dart';

import '../../../app/config/config_provider.dart';
import '../../../core/network/api_client.dart';
import '../../../core/network/auth_interceptor.dart';
import '../../../core/network/dio_factory.dart';
import '../../../core/storage/secure_token_storage.dart';
import '../../../core/storage/token_storage.dart';
import '../domain/auth_repository.dart';
import 'auth_api.dart';
import 'auth_repository_impl.dart';
import 'session_coordinator.dart';

TokenStorage createTokenStorage({required bool isWeb}) {
  return isWeb ? InMemoryTokenStorage() : SecureTokenStorage();
}

final tokenStorageProvider = Provider<TokenStorage>((ref) {
  return createTokenStorage(isWeb: kIsWeb);
});

final publicApiClientProvider = Provider<ApiClient>((ref) {
  final config = ref.watch(appConfigProvider);
  return ApiClient(createBaseDio(config));
});

final sessionCoordinatorProvider = Provider<SessionCoordinator>((ref) {
  final coordinator = SessionCoordinator(
    storage: ref.watch(tokenStorageProvider),
    publicClient: ref.watch(publicApiClientProvider),
    useWebCookies: kIsWeb,
  );
  ref.onDispose(coordinator.dispose);
  return coordinator;
});

final authorizedApiClientProvider = Provider<ApiClient>((ref) {
  final config = ref.watch(appConfigProvider);
  final dio = createBaseDio(config);
  dio.interceptors.add(
    AuthInterceptor(
      dio: dio,
      tokenProvider: ref.watch(sessionCoordinatorProvider),
    ),
  );
  return ApiClient(dio);
});

final authApiProvider = Provider<AuthApi>((ref) {
  return AuthApi(
    publicClient: ref.watch(publicApiClientProvider),
    authorizedClient: ref.watch(authorizedApiClientProvider),
    useWebAuth: kIsWeb,
  );
});

final authRepositoryProvider = Provider<AuthRepository>((ref) {
  return AuthRepositoryImpl(
    api: ref.watch(authApiProvider),
    session: ref.watch(sessionCoordinatorProvider),
  );
});

/// Exposed separately so tests can replace the expiry stream.
final sessionExpiredStreamProvider = Provider<Stream<void>>((ref) {
  return ref.watch(sessionCoordinatorProvider).expired;
});
