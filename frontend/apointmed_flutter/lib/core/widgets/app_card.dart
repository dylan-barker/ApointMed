import 'package:flutter/material.dart';

import '../../app/theme/app_tokens.dart';

class AppCard extends StatelessWidget {
  const AppCard({
    super.key,
    required this.child,
    this.padding,
    this.color,
    this.onTap,
  });

  final Widget child;
  final EdgeInsetsGeometry? padding;
  final Color? color;
  final VoidCallback? onTap;

  @override
  Widget build(BuildContext context) {
    final theme = Theme.of(context);
    final tokens = context.tokens;
    final isDark = context.isDarkMode;
    final resolvedPadding = padding ?? EdgeInsets.all(tokens.space16);
    final radius = BorderRadius.circular(tokens.radiusCard);

    final decoration = BoxDecoration(
      color: color ?? theme.colorScheme.surface,
      borderRadius: radius,
      border: isDark
          ? Border.all(color: theme.colorScheme.outlineVariant)
          : null,
      boxShadow: isDark
          ? null
          : [
              BoxShadow(
                color: theme.colorScheme.shadow.withValues(alpha: 0.08),
                blurRadius: 12,
                offset: const Offset(0, 4),
              ),
            ],
    );

    if (onTap == null) {
      return Container(
        padding: resolvedPadding,
        decoration: decoration,
        child: child,
      );
    }

    return Material(
      type: MaterialType.transparency,
      child: Ink(
        decoration: decoration,
        child: InkWell(
          borderRadius: radius,
          onTap: onTap,
          child: Padding(padding: resolvedPadding, child: child),
        ),
      ),
    );
  }
}
