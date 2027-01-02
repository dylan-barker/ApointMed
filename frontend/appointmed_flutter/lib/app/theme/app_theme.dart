import 'package:flutter/material.dart';

import 'app_tokens.dart';

/// Builds the light and dark themes defined in docs/design.md.
abstract final class AppTheme {
  static const String fontFamily = 'AtkinsonHyperlegibleNext';

  static const Color _lightPrimary = Color(0xFF2347E8);
  static const Color _lightOnPrimary = Color(0xFFFFFFFF);
  static const Color _lightPrimaryContainer = Color(0xFFE8EDFF);
  static const Color _lightBackground = Color(0xFFF5F7FB);
  static const Color _lightSurface = Color(0xFFFFFFFF);
  static const Color _lightTextPrimary = Color(0xFF0D1526);
  static const Color _lightTextSecondary = Color(0xFF526078);
  static const Color _lightOutline = Color(0xFF7B879C);
  static const Color _lightDivider = Color(0xFFE2E7F0);
  static const Color _lightError = Color(0xFFA5341F);

  static const Color _darkPrimary = Color(0xFF9DB0FF);
  static const Color _darkOnPrimary = Color(0xFF0B1648);
  static const Color _darkPrimaryContainer = Color(0xFF24326B);
  static const Color _darkBackground = Color(0xFF0B1020);
  static const Color _darkSurface = Color(0xFF141B2E);
  static const Color _darkTextPrimary = Color(0xFFE8ECF6);
  static const Color _darkTextSecondary = Color(0xFFA9B4CA);
  static const Color _darkOutline = Color(0xFF7F8BA3);
  static const Color _darkDivider = Color(0xFF29334A);
  static const Color _darkError = Color(0xFFF2B4A4);

  static ThemeData light() => _build(
    brightness: Brightness.light,
    colorScheme: const ColorScheme(
      brightness: Brightness.light,
      primary: _lightPrimary,
      onPrimary: _lightOnPrimary,
      primaryContainer: _lightPrimaryContainer,
      onPrimaryContainer: Color(0xFF0D1F73),
      secondary: Color(0xFF3F5C99),
      onSecondary: Color(0xFFFFFFFF),
      secondaryContainer: Color(0xFFDDE5F7),
      onSecondaryContainer: Color(0xFF14264D),
      tertiary: Color(0xFF2F5D6B),
      onTertiary: Color(0xFFFFFFFF),
      tertiaryContainer: Color(0xFFD5E8EE),
      onTertiaryContainer: Color(0xFF0B2B35),
      error: _lightError,
      onError: Color(0xFFFFF8F5),
      errorContainer: Color(0xFFFAE1D8),
      onErrorContainer: Color(0xFF6A1B0D),
      surface: _lightSurface,
      onSurface: _lightTextPrimary,
      onSurfaceVariant: _lightTextSecondary,
      surfaceDim: Color(0xFFDDE2EE),
      surfaceBright: Color(0xFFFFFFFF),
      surfaceContainerLowest: Color(0xFFFFFFFF),
      surfaceContainerLow: Color(0xFFF8FAFD),
      surfaceContainer: Color(0xFFF1F4F9),
      surfaceContainerHigh: Color(0xFFEBEFF6),
      surfaceContainerHighest: Color(0xFFE5EAF3),
      outline: _lightOutline,
      outlineVariant: _lightDivider,
      shadow: _lightTextPrimary,
      scrim: Color(0xFF000000),
      inverseSurface: Color(0xFF1B2540),
      onInverseSurface: Color(0xFFE8ECF6),
      inversePrimary: Color(0xFF9DB0FF),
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
      onPrimaryContainer: Color(0xFFDFE5FF),
      secondary: Color(0xFFB4C3F0),
      onSecondary: Color(0xFF1C2B4D),
      secondaryContainer: Color(0xFF2B3B60),
      onSecondaryContainer: Color(0xFFD8E2FF),
      tertiary: Color(0xFFA8CDD9),
      onTertiary: Color(0xFF0B2A33),
      tertiaryContainer: Color(0xFF1F3F4B),
      onTertiaryContainer: Color(0xFFCDE9F1),
      error: _darkError,
      onError: Color(0xFF5A1808),
      errorContainer: Color(0xFF5B2417),
      onErrorContainer: Color(0xFFFFDAD0),
      surface: _darkSurface,
      onSurface: _darkTextPrimary,
      onSurfaceVariant: _darkTextSecondary,
      surfaceDim: Color(0xFF0B1020),
      surfaceBright: Color(0xFF1E2740),
      surfaceContainerLowest: Color(0xFF0E1424),
      surfaceContainerLow: Color(0xFF141B2E),
      surfaceContainer: Color(0xFF181F34),
      surfaceContainerHigh: Color(0xFF1C253C),
      surfaceContainerHighest: Color(0xFF222C44),
      outline: _darkOutline,
      outlineVariant: _darkDivider,
      shadow: Color(0xFF000000),
      scrim: Color(0xFF000000),
      inverseSurface: Color(0xFFE8ECF6),
      onInverseSurface: Color(0xFF1B2438),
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
        backgroundColor: colorScheme.surface,
        foregroundColor: colorScheme.onSurface,
        elevation: 0,
        scrolledUnderElevation: 0,
        centerTitle: false,
        toolbarHeight: 72,
        shape: Border(bottom: BorderSide(color: colorScheme.outlineVariant)),
        titleTextStyle: textTheme.headlineSmall?.copyWith(
          fontSize: 22,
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
          side: BorderSide(color: colorScheme.outlineVariant),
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
          elevation: 0,
          shape: RoundedRectangleBorder(
            borderRadius: BorderRadius.circular(tokens.radiusControl),
          ),
          textStyle: textTheme.labelLarge?.copyWith(letterSpacing: 0.5),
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
          textStyle: textTheme.labelLarge?.copyWith(letterSpacing: 0.5),
          foregroundColor: colorScheme.primary,
          side: BorderSide(color: colorScheme.primary, width: 1.4),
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
          textStyle: textTheme.labelLarge?.copyWith(letterSpacing: 0.3),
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
      chipTheme: ChipThemeData(
        shape: RoundedRectangleBorder(
          borderRadius: BorderRadius.circular(tokens.radiusControl),
        ),
        side: BorderSide(color: colorScheme.outlineVariant),
        surfaceTintColor: Colors.transparent,
      ),
      dialogTheme: DialogThemeData(
        backgroundColor: colorScheme.surface,
        elevation: 0,
        surfaceTintColor: Colors.transparent,
        shape: RoundedRectangleBorder(
          borderRadius: BorderRadius.circular(tokens.radiusCard),
        ),
        titleTextStyle: textTheme.headlineSmall,
        contentTextStyle: textTheme.bodyLarge,
      ),
      bottomSheetTheme: BottomSheetThemeData(
        backgroundColor: colorScheme.surface,
        elevation: 0,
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
        height: 72,
        labelTextStyle: WidgetStateProperty.resolveWith((states) {
          final selected = states.contains(WidgetState.selected);
          return textTheme.labelMedium?.copyWith(
            color: selected
                ? colorScheme.onPrimaryContainer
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
        indicatorShape: const StadiumBorder(),
        selectedIconTheme: IconThemeData(color: colorScheme.onPrimaryContainer),
        unselectedIconTheme: IconThemeData(color: colorScheme.onSurfaceVariant),
        selectedLabelTextStyle: textTheme.labelLarge?.copyWith(
          color: colorScheme.onPrimaryContainer,
        ),
        unselectedLabelTextStyle: textTheme.labelLarge?.copyWith(
          color: colorScheme.onSurfaceVariant,
        ),
      ),
      snackBarTheme: SnackBarThemeData(
        behavior: SnackBarBehavior.floating,
        elevation: 0,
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
      dataTableTheme: DataTableThemeData(
        headingTextStyle: textTheme.labelMedium?.copyWith(
          color: colorScheme.onSurfaceVariant,
          letterSpacing: 0.8,
        ),
        dataTextStyle: textTheme.bodyMedium,
        dividerThickness: 1,
        headingRowColor: WidgetStatePropertyAll(
          colorScheme.surfaceContainerHighest.withValues(alpha: 0.45),
        ),
      ),
      tabBarTheme: TabBarThemeData(
        labelColor: colorScheme.primary,
        unselectedLabelColor: colorScheme.onSurfaceVariant,
        indicatorColor: colorScheme.primary,
        indicatorSize: TabBarIndicatorSize.tab,
        dividerColor: colorScheme.outlineVariant,
        labelStyle: textTheme.labelLarge,
        unselectedLabelStyle: textTheme.labelLarge?.copyWith(
          fontWeight: FontWeight.w500,
        ),
      ),
      cardColor: colorScheme.surface,
      focusColor: colorScheme.primary.withValues(alpha: 0.16),
      popupMenuTheme: PopupMenuThemeData(
        color: colorScheme.surface,
        elevation: 0,
        surfaceTintColor: Colors.transparent,
        shape: RoundedRectangleBorder(
          borderRadius: BorderRadius.circular(tokens.radiusCard),
          side: BorderSide(color: colorScheme.outlineVariant),
        ),
      ),
    );
  }

  static TextTheme _buildTextTheme(TextTheme base, ColorScheme scheme) {
    final color = scheme.onSurface;
    final secondary = scheme.onSurfaceVariant;

    final body = base
        .copyWith(
          displayLarge: base.displayLarge?.copyWith(
            fontSize: 40,
            height: 44 / 40,
            fontWeight: FontWeight.w600,
            letterSpacing: -0.8,
            color: color,
          ),
          displayMedium: base.displayMedium?.copyWith(
            fontSize: 34,
            height: 38 / 34,
            fontWeight: FontWeight.w600,
            letterSpacing: -0.6,
            color: color,
          ),
          displaySmall: base.displaySmall?.copyWith(
            fontSize: 28,
            height: 32 / 28,
            fontWeight: FontWeight.w600,
            letterSpacing: -0.4,
            color: color,
          ),
          headlineLarge: base.headlineLarge?.copyWith(
            fontSize: 30,
            height: 36 / 30,
            fontWeight: FontWeight.w600,
            letterSpacing: -0.4,
            color: color,
          ),
          headlineMedium: base.headlineMedium?.copyWith(
            fontSize: 28,
            height: 34 / 28,
            fontWeight: FontWeight.w600,
            letterSpacing: -0.3,
            color: color,
          ),
          headlineSmall: base.headlineSmall?.copyWith(
            fontSize: 22,
            height: 28 / 22,
            fontWeight: FontWeight.w600,
            letterSpacing: -0.2,
            color: color,
          ),
          titleLarge: base.titleLarge?.copyWith(
            fontSize: 20,
            height: 26 / 20,
            fontWeight: FontWeight.w600,
            letterSpacing: -0.2,
            color: color,
          ),
          titleMedium: base.titleMedium?.copyWith(
            fontSize: 16,
            height: 24 / 16,
            fontWeight: FontWeight.w700,
            color: color,
          ),
          titleSmall: base.titleSmall?.copyWith(
            fontSize: 14,
            height: 20 / 14,
            fontWeight: FontWeight.w700,
            color: color,
          ),
          bodyLarge: base.bodyLarge?.copyWith(
            fontSize: 16,
            height: 26 / 16,
            fontWeight: FontWeight.w400,
            color: color,
          ),
          bodyMedium: base.bodyMedium?.copyWith(
            fontSize: 16,
            height: 25 / 16,
            fontWeight: FontWeight.w400,
            color: color,
          ),
          bodySmall: base.bodySmall?.copyWith(
            fontSize: 13,
            height: 19 / 13,
            fontWeight: FontWeight.w400,
            color: secondary,
          ),
          labelLarge: base.labelLarge?.copyWith(
            fontSize: 14,
            height: 20 / 14,
            fontWeight: FontWeight.w700,
            letterSpacing: 0.3,
            color: color,
          ),
          labelMedium: base.labelMedium?.copyWith(
            fontSize: 12.5,
            height: 18 / 12.5,
            fontWeight: FontWeight.w700,
            letterSpacing: 0.4,
            color: color,
          ),
          labelSmall: base.labelSmall?.copyWith(
            fontSize: 12,
            height: 17 / 12,
            fontWeight: FontWeight.w400,
            letterSpacing: 0.3,
            color: secondary,
          ),
        )
        .apply(fontFamily: fontFamily);

    return body;
  }
}
