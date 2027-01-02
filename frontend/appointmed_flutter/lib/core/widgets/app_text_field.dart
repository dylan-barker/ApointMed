import 'package:flutter/material.dart';

import '../../app/theme/app_tokens.dart';

class AppTextField extends StatefulWidget {
  const AppTextField({
    super.key,
    required this.label,
    this.controller,
    this.validator,
    this.externalError,
    this.hintText,
    this.obscureText = false,
    this.keyboardType,
    this.textInputAction,
    this.autofillHints,
    this.onChanged,
    this.onFieldSubmitted,
    this.enabled = true,
    this.helperText,
  });

  final String label;
  final TextEditingController? controller;
  final String? Function(String? value)? validator;

  /// Error returned by the API for this field. Shown in addition to local
  /// validation and cleared by the parent when the field changes.
  final String? externalError;
  final String? hintText;
  final bool obscureText;
  final TextInputType? keyboardType;
  final TextInputAction? textInputAction;
  final Iterable<String>? autofillHints;
  final ValueChanged<String>? onChanged;
  final ValueChanged<String>? onFieldSubmitted;
  final bool enabled;
  final String? helperText;

  @override
  State<AppTextField> createState() => _AppTextFieldState();
}

class _AppTextFieldState extends State<AppTextField> {
  late bool _obscured;

  @override
  void initState() {
    super.initState();
    _obscured = widget.obscureText;
  }

  @override
  void didUpdateWidget(AppTextField oldWidget) {
    super.didUpdateWidget(oldWidget);
    if (!widget.obscureText) {
      _obscured = false;
    } else if (!oldWidget.obscureText) {
      _obscured = true;
    }
  }

  @override
  Widget build(BuildContext context) {
    final theme = Theme.of(context);
    final tokens = context.tokens;
    final colorScheme = theme.colorScheme;

    return FormField<String>(
      initialValue: widget.controller?.text ?? '',
      autovalidateMode: AutovalidateMode.onUserInteraction,
      validator: (value) => widget.validator?.call(value),
      builder: (field) {
        final error = field.errorText ?? widget.externalError;

        return Column(
          crossAxisAlignment: CrossAxisAlignment.start,
          children: [
            Text(widget.label, style: theme.textTheme.labelLarge),
            SizedBox(height: tokens.space8),
            Semantics(
              label: widget.label,
              child: TextField(
                controller: widget.controller,
                enabled: widget.enabled,
                keyboardType: widget.keyboardType,
                textInputAction: widget.textInputAction,
                autofillHints: widget.autofillHints,
                obscureText: widget.obscureText && _obscured,
                onChanged: (value) {
                  field.didChange(value);
                  widget.onChanged?.call(value);
                },
                onSubmitted: widget.onFieldSubmitted,
                style: theme.textTheme.bodyLarge,
                decoration: InputDecoration(
                  hintText: widget.hintText,
                  suffixIcon: widget.obscureText
                      ? IconButton(
                          onPressed: () {
                            setState(() => _obscured = !_obscured);
                          },
                          tooltip: _obscured
                              ? 'Show password'
                              : 'Hide password',
                          icon: Icon(
                            _obscured
                                ? Icons.visibility_outlined
                                : Icons.visibility_off_outlined,
                            size: tokens.iconRegular,
                          ),
                        )
                      : null,
                  enabled: widget.enabled,
                ),
              ),
            ),
            if (widget.helperText != null && error == null) ...[
              SizedBox(height: tokens.space4),
              Text(widget.helperText!, style: theme.textTheme.bodySmall),
            ],
            if (error != null) ...[
              SizedBox(height: tokens.space4),
              Row(
                crossAxisAlignment: CrossAxisAlignment.start,
                children: [
                  Icon(
                    Icons.error_outline,
                    size: tokens.iconSmall,
                    color: colorScheme.error,
                  ),
                  SizedBox(width: tokens.space4),
                  Expanded(
                    child: Text(
                      error,
                      style: theme.textTheme.bodySmall?.copyWith(
                        color: colorScheme.error,
                      ),
                    ),
                  ),
                ],
              ),
            ],
          ],
        );
      },
    );
  }
}
