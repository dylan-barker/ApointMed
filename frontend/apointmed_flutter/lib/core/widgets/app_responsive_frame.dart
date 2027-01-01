import 'package:flutter/material.dart';

import '../../app/theme/app_tokens.dart';
import '../constants/app_breakpoints.dart';

/// Applies the design.md margin for each window size and limits content width.
class AppResponsiveFrame extends StatelessWidget {
  const AppResponsiveFrame({
    super.key,
    required this.child,
    this.maxWidth,
    this.applyHorizontalPadding = true,
  });

  final Widget child;

  /// Defaults to the content width limit (1200). Forms pass 600.
  final double? maxWidth;
  final bool applyHorizontalPadding;

  @override
  Widget build(BuildContext context) {
    final tokens = context.tokens;
    final size = WindowSize.of(context);
    final horizontal = switch (size) {
      WindowSize.mobile => tokens.space16,
      WindowSize.tablet => tokens.space24,
      WindowSize.desktop => tokens.space32,
    };
    final limit = maxWidth ?? tokens.contentMaxWidth;

    return Align(
      alignment: Alignment.topCenter,
      child: ConstrainedBox(
        constraints: BoxConstraints(maxWidth: limit),
        child: Padding(
          padding: EdgeInsets.symmetric(
            horizontal: applyHorizontalPadding ? horizontal : 0,
          ),
          child: child,
        ),
      ),
    );
  }
}
