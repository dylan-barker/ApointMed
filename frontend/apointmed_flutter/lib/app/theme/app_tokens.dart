import 'package:flutter/material.dart';

/// Design tokens shared by every widget: spacing, shapes and layout limits.
@immutable
class AppTokens extends ThemeExtension<AppTokens> {
  const AppTokens({
    this.space4 = 4,
    this.space8 = 8,
    this.space12 = 12,
    this.space16 = 16,
    this.space24 = 24,
    this.space32 = 32,
    this.space48 = 48,
    this.radiusCard = 16,
    this.radiusControl = 12,
    this.radiusPill = 999,
    this.radiusSheet = 24,
    this.iconSmall = 16,
    this.iconMedium = 20,
    this.iconRegular = 24,
    this.iconLarge = 32,
    this.buttonHeight = 52,
    this.minTouchTarget = 48,
    this.formMaxWidth = 600,
    this.contentMaxWidth = 1200,
  });

  final double space4;
  final double space8;
  final double space12;
  final double space16;
  final double space24;
  final double space32;
  final double space48;

  final double radiusCard;
  final double radiusControl;
  final double radiusPill;
  final double radiusSheet;

  final double iconSmall;
  final double iconMedium;
  final double iconRegular;
  final double iconLarge;

  final double buttonHeight;
  final double minTouchTarget;
  final double formMaxWidth;
  final double contentMaxWidth;

  @override
  AppTokens copyWith({
    double? space4,
    double? space8,
    double? space12,
    double? space16,
    double? space24,
    double? space32,
    double? space48,
    double? radiusCard,
    double? radiusControl,
    double? radiusPill,
    double? radiusSheet,
    double? iconSmall,
    double? iconMedium,
    double? iconRegular,
    double? iconLarge,
    double? buttonHeight,
    double? minTouchTarget,
    double? formMaxWidth,
    double? contentMaxWidth,
  }) {
    return AppTokens(
      space4: space4 ?? this.space4,
      space8: space8 ?? this.space8,
      space12: space12 ?? this.space12,
      space16: space16 ?? this.space16,
      space24: space24 ?? this.space24,
      space32: space32 ?? this.space32,
      space48: space48 ?? this.space48,
      radiusCard: radiusCard ?? this.radiusCard,
      radiusControl: radiusControl ?? this.radiusControl,
      radiusPill: radiusPill ?? this.radiusPill,
      radiusSheet: radiusSheet ?? this.radiusSheet,
      iconSmall: iconSmall ?? this.iconSmall,
      iconMedium: iconMedium ?? this.iconMedium,
      iconRegular: iconRegular ?? this.iconRegular,
      iconLarge: iconLarge ?? this.iconLarge,
      buttonHeight: buttonHeight ?? this.buttonHeight,
      minTouchTarget: minTouchTarget ?? this.minTouchTarget,
      formMaxWidth: formMaxWidth ?? this.formMaxWidth,
      contentMaxWidth: contentMaxWidth ?? this.contentMaxWidth,
    );
  }

  @override
  AppTokens lerp(AppTokens? other, double t) {
    if (other is! AppTokens) {
      return this;
    }

    return AppTokens(
      space4: lerpDouble(space4, other.space4, t),
      space8: lerpDouble(space8, other.space8, t),
      space12: lerpDouble(space12, other.space12, t),
      space16: lerpDouble(space16, other.space16, t),
      space24: lerpDouble(space24, other.space24, t),
      space32: lerpDouble(space32, other.space32, t),
      space48: lerpDouble(space48, other.space48, t),
      radiusCard: lerpDouble(radiusCard, other.radiusCard, t),
      radiusControl: lerpDouble(radiusControl, other.radiusControl, t),
      radiusPill: lerpDouble(radiusPill, other.radiusPill, t),
      radiusSheet: lerpDouble(radiusSheet, other.radiusSheet, t),
      iconSmall: lerpDouble(iconSmall, other.iconSmall, t),
      iconMedium: lerpDouble(iconMedium, other.iconMedium, t),
      iconRegular: lerpDouble(iconRegular, other.iconRegular, t),
      iconLarge: lerpDouble(iconLarge, other.iconLarge, t),
      buttonHeight: lerpDouble(buttonHeight, other.buttonHeight, t),
      minTouchTarget: lerpDouble(minTouchTarget, other.minTouchTarget, t),
      formMaxWidth: lerpDouble(formMaxWidth, other.formMaxWidth, t),
      contentMaxWidth: lerpDouble(contentMaxWidth, other.contentMaxWidth, t),
    );
  }

  static double lerpDouble(double a, double b, double t) => a + (b - a) * t;
}

@immutable
class StatusColorPair {
  const StatusColorPair({required this.text, required this.fill});

  final Color text;
  final Color fill;
}

/// Status badge colours from docs/design.md. Every badge pairs the colour with
/// an icon and a label, so colour is never the only signal.
@immutable
class AppStatusColors extends ThemeExtension<AppStatusColors> {
  const AppStatusColors({
    required this.pending,
    required this.confirmed,
    required this.cancelled,
    required this.completed,
    required this.noShow,
  });

  final StatusColorPair pending;
  final StatusColorPair confirmed;
  final StatusColorPair cancelled;
  final StatusColorPair completed;
  final StatusColorPair noShow;

  static const AppStatusColors light = AppStatusColors(
    pending: StatusColorPair(text: Color(0xFF7A4F00), fill: Color(0xFFFFF1CC)),
    confirmed: StatusColorPair(
      text: Color(0xFF0B5D3B),
      fill: Color(0xFFDDF3E7),
    ),
    cancelled: StatusColorPair(
      text: Color(0xFF8C1D18),
      fill: Color(0xFFFCE4E2),
    ),
    completed: StatusColorPair(
      text: Color(0xFF1D4E89),
      fill: Color(0xFFE1EDFB),
    ),
    noShow: StatusColorPair(text: Color(0xFF5B3A78), fill: Color(0xFFF0E6F7)),
  );

  static const AppStatusColors dark = AppStatusColors(
    pending: StatusColorPair(text: Color(0xFFFFD98A), fill: Color(0xFF3D2E05)),
    confirmed: StatusColorPair(
      text: Color(0xFF9FE0BC),
      fill: Color(0xFF0F3525),
    ),
    cancelled: StatusColorPair(
      text: Color(0xFFFFB4AB),
      fill: Color(0xFF46201D),
    ),
    completed: StatusColorPair(
      text: Color(0xFFB5D3FF),
      fill: Color(0xFF152C47),
    ),
    noShow: StatusColorPair(text: Color(0xFFDCC2F0), fill: Color(0xFF33223F)),
  );

  @override
  AppStatusColors copyWith({
    StatusColorPair? pending,
    StatusColorPair? confirmed,
    StatusColorPair? cancelled,
    StatusColorPair? completed,
    StatusColorPair? noShow,
  }) {
    return AppStatusColors(
      pending: pending ?? this.pending,
      confirmed: confirmed ?? this.confirmed,
      cancelled: cancelled ?? this.cancelled,
      completed: completed ?? this.completed,
      noShow: noShow ?? this.noShow,
    );
  }

  @override
  AppStatusColors lerp(AppStatusColors? other, double t) {
    if (other is! AppStatusColors) {
      return this;
    }

    return AppStatusColors(
      pending: _lerpPair(pending, other.pending, t),
      confirmed: _lerpPair(confirmed, other.confirmed, t),
      cancelled: _lerpPair(cancelled, other.cancelled, t),
      completed: _lerpPair(completed, other.completed, t),
      noShow: _lerpPair(noShow, other.noShow, t),
    );
  }

  static StatusColorPair _lerpPair(
    StatusColorPair a,
    StatusColorPair b,
    double t,
  ) {
    return StatusColorPair(
      text: Color.lerp(a.text, b.text, t)!,
      fill: Color.lerp(a.fill, b.fill, t)!,
    );
  }
}

extension AppThemeContext on BuildContext {
  AppTokens get tokens => Theme.of(this).extension<AppTokens>()!;

  AppStatusColors get statusColors =>
      Theme.of(this).extension<AppStatusColors>()!;

  bool get isDarkMode => Theme.of(this).brightness == Brightness.dark;
}
