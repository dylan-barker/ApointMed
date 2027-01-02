import 'package:flutter/material.dart';

import '../../app/theme/app_tokens.dart';

class AppCard extends StatefulWidget {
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
  State<AppCard> createState() => _AppCardState();
}

class _AppCardState extends State<AppCard> {
  bool _focused = false;
  bool _hovered = false;

  @override
  Widget build(BuildContext context) {
    final theme = Theme.of(context);
    final tokens = context.tokens;
    final resolvedPadding = widget.padding ?? EdgeInsets.all(tokens.space16);
    final radius = BorderRadius.circular(tokens.radiusCard);

    final decoration = BoxDecoration(
      color: widget.color ?? theme.colorScheme.surface,
      borderRadius: radius,
      border: _focused
          ? Border.all(color: theme.colorScheme.primary, width: 2)
          : _hovered
          ? Border.all(
              color: theme.colorScheme.secondary.withValues(alpha: 0.65),
              width: 1.5,
            )
          : Border.all(color: theme.colorScheme.outlineVariant),
    );

    if (widget.onTap == null) {
      return Container(
        padding: resolvedPadding,
        decoration: decoration,
        child: widget.child,
      );
    }

    return Material(
      type: MaterialType.transparency,
      child: Ink(
        decoration: decoration,
        child: InkWell(
          borderRadius: radius,
          onTap: widget.onTap,
          onFocusChange: (focused) {
            if (mounted) {
              setState(() => _focused = focused);
            }
          },
          onHover: (hovered) {
            if (mounted) {
              setState(() => _hovered = hovered);
            }
          },
          focusColor: Colors.transparent,
          child: Padding(padding: resolvedPadding, child: widget.child),
        ),
      ),
    );
  }
}
