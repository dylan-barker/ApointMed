import 'package:flutter/material.dart';

import 'app_tokens.dart';

/// Builds the light and dark themes defined in docs/design.md.
abstract final class AppTheme {
  static const String fontFamily = 'AtkinsonHyperlegibleNext';

  static const Color _lightPrimary = Color(0xFF0F6E6E);
  static const Color _lightOnPrimary = Color(0xFFFFFFFF);
  static const Color _lightPrimaryContainer = Color(0xFFDDF0EE);
  static const Color _lightBackground = Color(0xFFF5F9F9);
  static const Color _lightSurface = Color(0xFFFFFFFF);
  static const Color _lightTextPrimary = Color(0xFF17302F);
  static const Color _lightTextSecondary = Color(0xFF4F6665);
  static const Color _lightOutline = Color(0xFF6B8281);
  static const Color _lightDivider = Color(0xFFDCE7E6);
  static const Color _lightError = Color(0xFFB3261E);

  static const Color _darkPrimary = Color(0xFF5CC8C2);
  static const Color _darkOnPrimary = Color(0xFF06302E);
  static const Color _darkPrimaryContainer = Color(0xFF1D4442);
  static const Color _darkBackground = Color(0xFF0F1918);
  static const Color _darkSurface = Color(0xFF172322);
  static const Color _darkTextPrimary = Color(0xFFE4F0EF);
  static const Color _darkTextSecondary = Color(0xFFA3BAB8);
  static const Color _darkOutline = Color(0xFF718D8B);
  static const Color _darkDivider = Color(0xFF2A3B3A);
  static const Color _darkError = Color(0xFFF2B8B5);

  static ThemeData light() => _build(
    brightness: Brightness.light,
    colorScheme: const ColorScheme(
      brightness: Brightness.light,
      primary: _lightPrimary,
      onPrimary: _lightOnPrimary,
      primaryContainer: _lightPrimaryContainer,
      onPrimaryContainer: _lightTextPrimary,
      secondary: _lightPrimary,
      onSecondary: _lightOnPrimary,
      secondaryContainer: _lightPrimaryContainer,
      onSecondaryContainer: _lightTextPrimary,
      tertiary: Color(0xFF1D4E89),
      onTertiary: Color(0xFFFFFFFF),
      error: _lightError,
      onError: Color(0xFFFFFFFF),
      errorContainer: Color(0xFFFCE4E2),
      onErrorContainer: Color(0xFF8C1D18),
      surface: _lightSurface,
      onSurface: _lightTextPrimary,
      onSurfaceVariant: _lightTextSecondary,
      surfaceContainerHighest: Color(0xFFEDF4F3),
      outline: _lightOutline,
      outlineVariant: _lightDivider,
      shadow: _lightTextPrimary,
      scrim: Color(0xFF000000),
      inverseSurface: _lightTextPrimary,
      onInverseSurface: _lightBackground,
      inversePrimary: _darkPrimary,
    ),
    scaffoldBackground: _lightBackground,
    statusColors: AppStatusColors.light,
  );

  static ThemeData dark() => _build(
    brightness: Brightness.dark,
    colorScheme: const ColorScheme(
      brightness: Brightness.dark,
      primary: _darkPrimary,
      onPrimary: _darkOnPrimary,
      primaryContainer: _darkPrimaryContainer,
      onPrimaryContainer: _darkTextPrimary,
      secondary: _darkPrimary,
      onSecondary: _darkOnPrimary,
      secondaryContainer: _darkPrimaryContainer,
      onSecondaryContainer: _darkTextPrimary,
      tertiary: Color(0xFFB5D3FF),
      onTertiary: Color(0xFF152C47),
      error: _darkError,
      onError: Color(0xFF601410),
      errorContainer: Color(0xFF46201D),
      onErrorContainer: Color(0xFFFFB4AB),
      surface: _darkSurface,
      onSurface: _darkTextPrimary,
      onSurfaceVariant: _darkTextSecondary,
      surfaceContainerHighest: Color(0xFF1E2C2B),
      outline: _darkOutline,
      outlineVariant: _darkDivider,
      shadow: Color(0xFF000000),
      scrim: Color(0xFF000000),
      inverseSurface: _darkTextPrimary,
      onInverseSurface: _darkSurface,
      inversePrimary: _lightPrimary,
    ),
    scaffoldBackground: _darkBackground,
    statusColors: AppStatusColors.dark,
  );

  static ThemeData _build({
    required Brightness brightness,
    required ColorScheme colorScheme,
    required Color scaffoldBackground,
    required AppStatusColors statusColors,
  }) {
    final isDark = brightness == Brightness.dark;
    final base = ThemeData(
      useMaterial3: true,
      brightness: brightness,
      colorScheme: colorScheme,
      fontFamily: fontFamily,
      scaffoldBackgroundColor: scaffoldBackground,
    );

    final textTheme = _buildTextTheme(base.textTheme, colorScheme);
    final tokens = const AppTokens();

    final inputBorder = OutlineInputBorder(
      borderRadius: BorderRadius.circular(tokens.radiusControl),
      borderSide: BorderSide(color: colorScheme.outline),
    );

    return base.copyWith(
      textTheme: textTheme,
      primaryTextTheme: textTheme,
      splashFactory: InkSparkle.splashFactory,
      visualDensity: VisualDensity.standard,
      extensions: [tokens, statusColors],
      appBarTheme: AppBarTheme(
        backgroundColor: scaffoldBackground,
        foregroundColor: colorScheme.onSurface,
        elevation: 0,
        scrolledUnderElevation: 0,
        centerTitle: false,
        titleTextStyle: textTheme.titleLarge?.copyWith(
          fontSize: 20,
          color: colorScheme.onSurface,
        ),
        iconTheme: IconThemeData(color: colorScheme.onSurface, size: 24),
      ),
      cardTheme: CardThemeData(
        color: colorScheme.surface,
        surfaceTintColor: Colors.transparent,
        elevation: 0,
        margin: EdgeInsets.zero,
        shape: RoundedRectangleBorder(
          borderRadius: BorderRadius.circular(tokens.radiusCard),
          side: isDark
              ? BorderSide(color: colorScheme.outlineVariant)
              : BorderSide.none,
        ),
      ),
      dividerTheme: DividerThemeData(
        color: colorScheme.outlineVariant,
        thickness: 1,
        space: 1,
      ),
      filledButtonTheme: FilledButtonThemeData(
        style: FilledButton.styleFrom(
          minimumSize: Size(0, tokens.buttonHeight),
          padding: EdgeInsets.symmetric(horizontal: tokens.space24),
          shape: RoundedRectangleBorder(
            borderRadius: BorderRadius.circular(tokens.radiusControl),
          ),
          textStyle: textTheme.labelLarge,
          backgroundColor: colorScheme.primary,
          foregroundColor: colorScheme.onPrimary,
          disabledBackgroundColor: colorScheme.onSurface.withValues(
            alpha: 0.12,
          ),
          disabledForegroundColor: colorScheme.onSurface.withValues(
            alpha: 0.38,
          ),
        ),
      ),
      outlinedButtonTheme: OutlinedButtonThemeData(
        style: OutlinedButton.styleFrom(
          minimumSize: Size(0, tokens.buttonHeight),
          padding: EdgeInsets.symmetric(horizontal: tokens.space24),
          shape: RoundedRectangleBorder(
            borderRadius: BorderRadius.circular(tokens.radiusControl),
          ),
          textStyle: textTheme.labelLarge,
          foregroundColor: colorScheme.primary,
          side: BorderSide(color: colorScheme.primary, width: 1.5),
          disabledForegroundColor: colorScheme.onSurface.withValues(
            alpha: 0.38,
          ),
        ),
      ),
      textButtonTheme: TextButtonThemeData(
        style: TextButton.styleFrom(
          minimumSize: Size(tokens.minTouchTarget, tokens.minTouchTarget),
          padding: EdgeInsets.symmetric(horizontal: tokens.space12),
          shape: RoundedRectangleBorder(
            borderRadius: BorderRadius.circular(tokens.radiusControl),
          ),
          textStyle: textTheme.labelLarge,
          foregroundColor: colorScheme.primary,
        ),
      ),
      iconButtonTheme: IconButtonThemeData(
        style: IconButton.styleFrom(
          minimumSize: Size(tokens.minTouchTarget, tokens.minTouchTarget),
        ),
      ),
      inputDecorationTheme: InputDecorationTheme(
        filled: true,
        fillColor: colorScheme.surface,
        contentPadding: EdgeInsets.symmetric(
          horizontal: tokens.space16,
          vertical: tokens.space16,
        ),
        hintStyle: textTheme.bodyLarge?.copyWith(
          color: colorScheme.onSurfaceVariant,
        ),
        border: inputBorder,
        enabledBorder: inputBorder,
        focusedBorder: inputBorder.copyWith(
          borderSide: BorderSide(color: colorScheme.primary, width: 2),
        ),
        errorBorder: inputBorder.copyWith(
          borderSide: BorderSide(color: colorScheme.error),
        ),
        focusedErrorBorder: inputBorder.copyWith(
          borderSide: BorderSide(color: colorScheme.error, width: 2),
        ),
        disabledBorder: inputBorder.copyWith(
          borderSide: BorderSide(
            color: colorScheme.outlineVariant.withValues(alpha: 0.6),
          ),
        ),
      ),
      dialogTheme: DialogThemeData(
        backgroundColor: colorScheme.surface,
        surfaceTintColor: Colors.transparent,
        shape: RoundedRectangleBorder(
          borderRadius: BorderRadius.circular(tokens.radiusCard),
        ),
        titleTextStyle: textTheme.titleLarge,
        contentTextStyle: textTheme.bodyLarge,
      ),
      bottomSheetTheme: BottomSheetThemeData(
        backgroundColor: colorScheme.surface,
        surfaceTintColor: Colors.transparent,
        shape: RoundedRectangleBorder(
          borderRadius: BorderRadius.vertical(
            top: Radius.circular(tokens.radiusSheet),
          ),
        ),
      ),
      navigationBarTheme: NavigationBarThemeData(
        backgroundColor: colorScheme.surface,
        indicatorColor: colorScheme.primaryContainer,
        surfaceTintColor: Colors.transparent,
        elevation: 0,
        labelTextStyle: WidgetStateProperty.resolveWith((states) {
          final selected = states.contains(WidgetState.selected);
          return textTheme.labelMedium?.copyWith(
            color: selected
                ? colorScheme.onSurface
                : colorScheme.onSurfaceVariant,
          );
        }),
        iconTheme: WidgetStateProperty.resolveWith((states) {
          final selected = states.contains(WidgetState.selected);
          return IconThemeData(
            color: selected
                ? colorScheme.onPrimaryContainer
                : colorScheme.onSurfaceVariant,
          );
        }),
      ),
      navigationRailTheme: NavigationRailThemeData(
        backgroundColor: colorScheme.surface,
        indicatorColor: colorScheme.primaryContainer,
        selectedIconTheme: IconThemeData(color: colorScheme.onPrimaryContainer),
        unselectedIconTheme: IconThemeData(color: colorScheme.onSurfaceVariant),
        selectedLabelTextStyle: textTheme.labelLarge?.copyWith(
          color: colorScheme.onSurface,
        ),
        unselectedLabelTextStyle: textTheme.labelLarge?.copyWith(
          color: colorScheme.onSurfaceVariant,
        ),
      ),
      snackBarTheme: SnackBarThemeData(
        behavior: SnackBarBehavior.floating,
        backgroundColor: colorScheme.inverseSurface,
        contentTextStyle: textTheme.bodyMedium?.copyWith(
          color: colorScheme.onInverseSurface,
        ),
        shape: RoundedRectangleBorder(
          borderRadius: BorderRadius.circular(tokens.radiusControl),
        ),
      ),
      progressIndicatorTheme: ProgressIndicatorThemeData(
        color: colorScheme.primary,
      ),
      cardColor: colorScheme.surface,
      focusColor: colorScheme.primary.withValues(alpha: 0.12),
    );
  }

  static TextTheme _buildTextTheme(TextTheme base, ColorScheme scheme) {
    final color = scheme.onSurface;
    final secondary = scheme.onSurfaceVariant;

    return base
        .copyWith(
          displayLarge: base.displayLarge?.copyWith(
            fontSize: 32,
            height: 40 / 32,
            fontWeight: FontWeight.w700,
            color: color,
          ),
          displayMedium: base.displayMedium?.copyWith(
            fontSize: 28,
            height: 36 / 28,
            fontWeight: FontWeight.w700,
            color: color,
          ),
          displaySmall: base.displaySmall?.copyWith(
            fontSize: 24,
            height: 32 / 24,
            fontWeight: FontWeight.w700,
            color: color,
          ),
          headlineLarge: base.headlineLarge?.copyWith(
            fontSize: 24,
            height: 32 / 24,
            fontWeight: FontWeight.w700,
            color: color,
          ),
          headlineMedium: base.headlineMedium?.copyWith(
            fontSize: 24,
            height: 32 / 24,
            fontWeight: FontWeight.w700,
            color: color,
          ),
          headlineSmall: base.headlineSmall?.copyWith(
            fontSize: 20,
            height: 28 / 20,
            fontWeight: FontWeight.w600,
            color: color,
          ),
          titleLarge: base.titleLarge?.copyWith(
            fontSize: 18,
            height: 26 / 18,
            fontWeight: FontWeight.w600,
            color: color,
          ),
          titleMedium: base.titleMedium?.copyWith(
            fontSize: 16,
            height: 24 / 16,
            fontWeight: FontWeight.w600,
            color: color,
          ),
          titleSmall: base.titleSmall?.copyWith(
            fontSize: 14,
            height: 20 / 14,
            fontWeight: FontWeight.w600,
            color: color,
          ),
          bodyLarge: base.bodyLarge?.copyWith(
            fontSize: 16,
            height: 24 / 16,
            fontWeight: FontWeight.w400,
            color: color,
          ),
          bodyMedium: base.bodyMedium?.copyWith(
            fontSize: 16,
            height: 24 / 16,
            fontWeight: FontWeight.w400,
            color: color,
          ),
          bodySmall: base.bodySmall?.copyWith(
            fontSize: 13,
            height: 18 / 13,
            fontWeight: FontWeight.w400,
            color: secondary,
          ),
          labelLarge: base.labelLarge?.copyWith(
            fontSize: 14,
            height: 20 / 14,
            fontWeight: FontWeight.w600,
            color: color,
          ),
          labelMedium: base.labelMedium?.copyWith(
            fontSize: 13,
            height: 18 / 13,
            fontWeight: FontWeight.w600,
            color: color,
          ),
          labelSmall: base.labelSmall?.copyWith(
            fontSize: 13,
            height: 18 / 13,
            fontWeight: FontWeight.w400,
            color: secondary,
          ),
        )
        .apply(fontFamily: fontFamily);
  }
}
