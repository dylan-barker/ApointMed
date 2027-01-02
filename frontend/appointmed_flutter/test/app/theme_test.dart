import 'package:appointmed_flutter/app/theme/app_theme.dart';
import 'package:appointmed_flutter/app/theme/app_tokens.dart';
import 'package:appointmed_flutter/app/theme/theme_mode_controller.dart';
import 'package:appointmed_flutter/core/storage/settings_store.dart';
import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:flutter_test/flutter_test.dart';

import '../support/test_app.dart';

void main() {
  test('light and dark themes carry the cool palette and shape tokens', () {
    final light = AppTheme.light();
    final dark = AppTheme.dark();

    expect(light.brightness, Brightness.light);
    expect(dark.brightness, Brightness.dark);
    expect(
      [
        light.colorScheme.primary,
        light.colorScheme.onPrimary,
        light.colorScheme.primaryContainer,
        light.colorScheme.onPrimaryContainer,
        light.scaffoldBackgroundColor,
        light.colorScheme.surface,
        light.colorScheme.onSurface,
        light.colorScheme.onSurfaceVariant,
        light.colorScheme.outline,
        light.colorScheme.outlineVariant,
      ],
      const [
        Color(0xFF2347E8),
        Color(0xFFFFFFFF),
        Color(0xFFE8EDFF),
        Color(0xFF0D1F73),
        Color(0xFFF5F7FB),
        Color(0xFFFFFFFF),
        Color(0xFF0D1526),
        Color(0xFF526078),
        Color(0xFF7B879C),
        Color(0xFFE2E7F0),
      ],
    );
    expect(
      [
        dark.colorScheme.primary,
        dark.colorScheme.onPrimary,
        dark.colorScheme.primaryContainer,
        dark.colorScheme.onPrimaryContainer,
        dark.scaffoldBackgroundColor,
        dark.colorScheme.surface,
        dark.colorScheme.onSurface,
        dark.colorScheme.onSurfaceVariant,
        dark.colorScheme.outline,
        dark.colorScheme.outlineVariant,
      ],
      const [
        Color(0xFF9DB0FF),
        Color(0xFF0B1648),
        Color(0xFF24326B),
        Color(0xFFDFE5FF),
        Color(0xFF0B1020),
        Color(0xFF141B2E),
        Color(0xFFE8ECF6),
        Color(0xFFA9B4CA),
        Color(0xFF7F8BA3),
        Color(0xFF29334A),
      ],
    );
    expect(light.textTheme.bodyLarge?.fontFamily, AppTheme.fontFamily);
    expect(dark.textTheme.bodyLarge?.fontFamily, AppTheme.fontFamily);
    expect(light.textTheme.headlineLarge?.fontFamily, AppTheme.fontFamily);
    expect(dark.textTheme.displayLarge?.fontFamily, AppTheme.fontFamily);
    expect(light.extension<AppTokens>(), isNotNull);
    expect(dark.extension<AppTokens>(), isNotNull);
    expect(light.extension<AppStatusColors>(), isNotNull);
    expect(dark.extension<AppStatusColors>(), isNotNull);
    expect(
      light.extension<AppStatusColors>()!.confirmed.fill,
      isNot(dark.extension<AppStatusColors>()!.confirmed.fill),
    );
    expect(light.filledButtonTheme.style?.minimumSize?.resolve({})?.height, 52);
    expect(light.extension<AppTokens>()!.radiusCard, 14);
    expect(light.extension<AppTokens>()!.radiusControl, 10);
    expect(light.appBarTheme.backgroundColor, light.colorScheme.surface);
    expect(
      light.navigationBarTheme.indicatorColor,
      light.colorScheme.primaryContainer,
    );
    expect(
      light.navigationRailTheme.indicatorColor,
      light.colorScheme.primaryContainer,
    );
  });

  test(
    'AppTokens copyWith, lerp and status colours behave like a theme extension',
    () {
      const tokens = AppTokens();
      expect(tokens.space16, 16);
      expect(tokens.copyWith(space16: 20).space16, 20);
      expect(tokens.copyWith(space16: 20).space8, tokens.space8);

      final half = tokens.lerp(tokens.copyWith(space16: 32), 0.5);
      expect(half.space16, 24);

      const status = AppStatusColors.light;
      final changed = status.copyWith(
        pending: const StatusColorPair(text: Colors.black, fill: Colors.white),
      );
      expect(changed.pending.fill, Colors.white);
      expect(changed.confirmed, status.confirmed);
      expect(status.lerp(AppStatusColors.dark, 0.5).pending.fill, isNotNull);
    },
  );

  test('ThemeModeController loads and persists the chosen theme', () async {
    final store = InMemorySettingsStore(mode: ThemeMode.dark);
    final container = ProviderContainer(
      overrides: [settingsStoreProvider.overrideWithValue(store)],
    );
    addTearDown(container.dispose);

    expect(container.read(themeModeProvider), ThemeMode.system);
    await Future<void>.delayed(Duration.zero);
    expect(container.read(themeModeProvider), ThemeMode.dark);

    await container.read(themeModeProvider.notifier).setMode(ThemeMode.light);

    expect(store.mode, ThemeMode.light);
    expect(container.read(themeModeProvider), ThemeMode.light);
  });

  test('ThemeModeController ignores storage failures', () async {
    final container = ProviderContainer(
      overrides: [
        settingsStoreProvider.overrideWithValue(_ThrowingSettingsStore()),
      ],
    );
    addTearDown(container.dispose);

    await Future<void>.delayed(Duration.zero);
    expect(container.read(themeModeProvider), ThemeMode.system);

    await container.read(themeModeProvider.notifier).setMode(ThemeMode.dark);
    expect(container.read(themeModeProvider), ThemeMode.dark);
  });
}

class _ThrowingSettingsStore implements SettingsStore {
  @override
  Future<ThemeMode?> readThemeMode() => Future.error(StateError('no plugin'));

  @override
  Future<void> writeThemeMode(ThemeMode mode) =>
      Future.error(StateError('no plugin'));
}
