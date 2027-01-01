import 'dart:async';

import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../../core/storage/settings_store.dart';

final settingsStoreProvider = Provider<SettingsStore>((ref) {
  return const SharedPreferencesSettingsStore();
});

final themeModeProvider = NotifierProvider<ThemeModeController, ThemeMode>(
  ThemeModeController.new,
);

class ThemeModeController extends Notifier<ThemeMode> {
  @override
  ThemeMode build() {
    unawaited(_load());
    return ThemeMode.system;
  }

  Future<void> _load() async {
    try {
      final stored = await ref.read(settingsStoreProvider).readThemeMode();
      if (stored != null && ref.mounted) {
        state = stored;
      }
    } catch (_) {
      // Preferences are optional; fall back to the system theme.
    }
  }

  Future<void> setMode(ThemeMode mode) async {
    state = mode;
    try {
      await ref.read(settingsStoreProvider).writeThemeMode(mode);
    } catch (_) {
      // Keep the in-memory choice even when persistence is unavailable.
    }
  }
}
