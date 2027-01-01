import 'package:flutter/material.dart';

import '../../app/theme/app_tokens.dart';

enum AppButtonVariant { primary, secondary, destructive }

class AppButton extends StatelessWidget {
  const AppButton({
    super.key,
    required this.label,
    required this.onPressed,
    this.variant = AppButtonVariant.primary,
    this.isLoading = false,
    this.icon,
    this.expand = false,
  });

  final String label;
  final VoidCallback? onPressed;
  final AppButtonVariant variant;
  final bool isLoading;
  final IconData? icon;
  final bool expand;

  @override
  Widget build(BuildContext context) {
    final theme = Theme.of(context);
    final tokens = context.tokens;
    final isEnabled = onPressed != null && !isLoading;

    final Widget content = Row(
      mainAxisSize: MainAxisSize.min,
      mainAxisAlignment: MainAxisAlignment.center,
      children: [
        if (isLoading) ...[
          SizedBox(
            width: tokens.iconMedium,
            height: tokens.iconMedium,
            child: CircularProgressIndicator(
              strokeWidth: 2,
              color: _spinnerColor(theme),
            ),
          ),
          SizedBox(width: tokens.space8),
        ] else if (icon != null) ...[
          Icon(icon, size: tokens.iconMedium),
          SizedBox(width: tokens.space8),
        ],
        Flexible(child: Text(label, overflow: TextOverflow.ellipsis)),
      ],
    );

    final Widget button = switch (variant) {
      AppButtonVariant.primary => FilledButton(
        onPressed: isEnabled ? onPressed : null,
        child: content,
      ),
      AppButtonVariant.secondary => OutlinedButton(
        onPressed: isEnabled ? onPressed : null,
        child: content,
      ),
      AppButtonVariant.destructive => OutlinedButton(
        onPressed: isEnabled ? onPressed : null,
        style: OutlinedButton.styleFrom(
          foregroundColor: theme.colorScheme.error,
          side: BorderSide(color: theme.colorScheme.error, width: 1.5),
        ),
        child: content,
      ),
    };

    final wrapped = Semantics(
      button: true,
      enabled: isEnabled,
      label: isLoading ? '$label, in progress' : null,
      child: button,
    );

    return expand ? SizedBox(width: double.infinity, child: wrapped) : wrapped;
  }

  Color _spinnerColor(ThemeData theme) {
    return switch (variant) {
      AppButtonVariant.primary => theme.colorScheme.onPrimary,
      AppButtonVariant.secondary => theme.colorScheme.primary,
      AppButtonVariant.destructive => theme.colorScheme.error,
    };
  }
}
