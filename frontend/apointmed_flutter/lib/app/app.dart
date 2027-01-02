import 'dart:async';

import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../core/services/deep_link_provider.dart';
import 'router/app_router.dart';
import 'router/deep_link_mapper.dart';
import 'theme/app_theme.dart';
import 'theme/theme_mode_controller.dart';

class AppointMedApp extends ConsumerStatefulWidget {
  const AppointMedApp({super.key});

  @override
  ConsumerState<AppointMedApp> createState() => _AppointMedAppState();
}

class _AppointMedAppState extends ConsumerState<AppointMedApp> {
  StreamSubscription<Uri>? _linkSubscription;

  @override
  void initState() {
    super.initState();
    WidgetsBinding.instance.addPostFrameCallback((_) {
      unawaited(_startDeepLinks());
    });
  }

  Future<void> _startDeepLinks() async {
    if (!mounted) {
      return;
    }
    final service = ref.read(deepLinkServiceProvider);
    _linkSubscription = service.links.listen(_handleLink);
    final initialLink = await service.getInitialLink();
    if (initialLink != null) {
      _handleLink(initialLink);
    }
  }

  void _handleLink(Uri uri) {
    if (!mounted) {
      return;
    }
    final location = resetPasswordLocationFromUri(uri);
    if (location == null) {
      return;
    }
    ref.read(routerProvider).go(location);
  }

  @override
  void dispose() {
    _linkSubscription?.cancel();
    super.dispose();
  }

  @override
  Widget build(BuildContext context) {
    final themeMode = ref.watch(themeModeProvider);

    return MaterialApp.router(
      title: 'AppointMed',
      debugShowCheckedModeBanner: false,
      theme: AppTheme.light(),
      darkTheme: AppTheme.dark(),
      themeMode: themeMode,
      routerConfig: ref.watch(routerProvider),
    );
  }
}
