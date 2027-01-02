import 'dart:async';

import 'package:appointmed_flutter/app/app.dart';
import 'package:appointmed_flutter/app/config/app_config.dart';
import 'package:appointmed_flutter/app/config/config_provider.dart';
import 'package:appointmed_flutter/app/theme/theme_mode_controller.dart';
import 'package:appointmed_flutter/core/network/api_client.dart';
import 'package:appointmed_flutter/core/network/dio_factory.dart';
import 'package:appointmed_flutter/core/services/deep_link_provider.dart';
import 'package:appointmed_flutter/core/services/deep_link_service.dart';
import 'package:appointmed_flutter/core/storage/settings_store.dart';
import 'package:appointmed_flutter/features/authentication/data/authentication_providers.dart';
import 'package:appointmed_flutter/features/authentication/domain/auth_repository.dart';
import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:flutter_test/flutter_test.dart';

import 'fake_clinic_backend.dart';
import 'fake_http_adapter.dart';

final AppConfig testConfig = AppConfig(
  environment: AppEnvironment.dev,
  apiBaseUrl: Uri.parse('http://localhost:5080'),
);

class FakeDeepLinkService implements DeepLinkService {
  FakeDeepLinkService({this.initialLink});

  Uri? initialLink;
  final StreamController<Uri> _controller = StreamController<Uri>.broadcast();

  @override
  Future<Uri?> getInitialLink() async => initialLink;

  @override
  Stream<Uri> get links => _controller.stream;

  void emit(Uri uri) => _controller.add(uri);

  Future<void> close() => _controller.close();
}

class InMemorySettingsStore implements SettingsStore {
  InMemorySettingsStore({this.mode});

  ThemeMode? mode;

  @override
  Future<ThemeMode?> readThemeMode() async => mode;

  @override
  Future<void> writeThemeMode(ThemeMode mode) async {
    this.mode = mode;
  }
}

Future<void> pumpTestApp(
  WidgetTester tester, {
  required AuthRepository authRepository,
  Stream<void>? sessionExpired,
  DeepLinkService? deepLinks,
  SettingsStore? settingsStore,
  FakeClinicBackend? clinicBackend,
}) async {
  final backend = clinicBackend ?? FakeClinicBackend();
  final dio = createBaseDio(testConfig)
    ..httpClientAdapter = FakeHttpAdapter(backend.handle);
  await tester.pumpWidget(
    ProviderScope(
      overrides: [
        appConfigProvider.overrideWithValue(testConfig),
        authRepositoryProvider.overrideWithValue(authRepository),
        authorizedApiClientProvider.overrideWithValue(ApiClient(dio)),
        sessionExpiredStreamProvider.overrideWithValue(
          sessionExpired ?? const Stream<void>.empty(),
        ),
        deepLinkServiceProvider.overrideWithValue(
          deepLinks ?? FakeDeepLinkService(),
        ),
        settingsStoreProvider.overrideWithValue(
          settingsStore ?? InMemorySettingsStore(),
        ),
      ],
      child: const AppointMedApp(),
    ),
  );
  await tester.pump();
  await tester.pumpAndSettle();
}
