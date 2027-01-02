import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';

import 'app/app.dart';
import 'app/config/app_config.dart';
import 'app/config/config_provider.dart';
import 'core/services/deep_link_provider.dart';
import 'core/services/deep_link_service.dart';

void main() {
  WidgetsFlutterBinding.ensureInitialized();
  final config = AppConfig.fromEnvironment();

  runApp(
    ProviderScope(
      overrides: [
        appConfigProvider.overrideWithValue(config),
        deepLinkServiceProvider.overrideWithValue(AppLinksDeepLinkService()),
      ],
      child: const AppointMedApp(),
    ),
  );
}
