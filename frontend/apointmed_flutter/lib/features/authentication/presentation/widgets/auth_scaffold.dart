import 'package:flutter/material.dart';

import '../../../../app/theme/app_theme.dart';
import '../../../../app/theme/app_tokens.dart';
import '../../../../core/widgets/app_brand.dart';

/// Shared layout for the sign-in, registration and password screens.
///
/// Wide screens get an editorial brand panel beside the form. Small screens
/// keep the same voice but stack the form under a compact wordmark.
class AuthScaffold extends StatelessWidget {
  const AuthScaffold({
    super.key,
    required this.title,
    required this.child,
    this.subtitle,
    this.footer,
    this.onBack,
  });

  final String title;
  final String? subtitle;
  final Widget child;
  final Widget? footer;
  final VoidCallback? onBack;

  @override
  Widget build(BuildContext context) {
    final wide = MediaQuery.sizeOf(context).width >= 900;
    final form = _AuthForm(
      title: title,
      subtitle: subtitle,
      footer: footer,
      onBack: onBack,
      child: child,
    );

    if (wide) {
      return Scaffold(
        body: Row(
          children: [
            const Expanded(flex: 5, child: _EditorialPanel()),
            Expanded(
              flex: 6,
              child: SafeArea(
                child: SingleChildScrollView(
                  padding: const EdgeInsets.fromLTRB(48, 56, 48, 40),
                  child: Align(
                    alignment: Alignment.topCenter,
                    child: ConstrainedBox(
                      constraints: const BoxConstraints(maxWidth: 440),
                      child: form,
                    ),
                  ),
                ),
              ),
            ),
          ],
        ),
      );
    }

    final theme = Theme.of(context);
    final tokens = context.tokens;

    return Scaffold(
      body: SafeArea(
        child: SingleChildScrollView(
          padding: EdgeInsets.symmetric(vertical: tokens.space24),
          child: Center(
            child: ConstrainedBox(
              constraints: BoxConstraints(maxWidth: tokens.formMaxWidth),
              child: Padding(
                padding: EdgeInsets.symmetric(horizontal: tokens.space24),
                child: Column(
                  crossAxisAlignment: CrossAxisAlignment.stretch,
                  children: [
                    AppBrand(
                      foreground: theme.colorScheme.primary,
                      fontSize: 24,
                    ),
                    SizedBox(height: tokens.space32),
                    form,
                  ],
                ),
              ),
            ),
          ),
        ),
      ),
    );
  }
}

class _AuthForm extends StatelessWidget {
  const _AuthForm({
    required this.title,
    required this.subtitle,
    required this.footer,
    required this.onBack,
    required this.child,
  });

  final String title;
  final String? subtitle;
  final Widget? footer;
  final VoidCallback? onBack;
  final Widget child;

  @override
  Widget build(BuildContext context) {
    final theme = Theme.of(context);
    final tokens = context.tokens;

    return Column(
      crossAxisAlignment: CrossAxisAlignment.stretch,
      children: [
        if (onBack != null) ...[
          Align(
            alignment: Alignment.centerLeft,
            child: IconButton(
              onPressed: onBack,
              tooltip: 'Back',
              icon: const Icon(Icons.arrow_back),
            ),
          ),
          SizedBox(height: tokens.space8),
        ],
        Text(title, style: theme.textTheme.headlineLarge),
        if (subtitle != null) ...[
          SizedBox(height: tokens.space8),
          Text(
            subtitle!,
            style: theme.textTheme.bodyMedium?.copyWith(
              color: theme.colorScheme.onSurfaceVariant,
            ),
          ),
        ],
        SizedBox(height: tokens.space24),
        child,
        if (footer != null) ...[SizedBox(height: tokens.space24), footer!],
      ],
    );
  }
}

class _EditorialPanel extends StatelessWidget {
  const _EditorialPanel();

  @override
  Widget build(BuildContext context) {
    final theme = Theme.of(context);
    final paper = AppTheme.paperOnPine;

    return ColoredBox(
      color: AppTheme.pine,
      child: SafeArea(
        child: Padding(
          padding: const EdgeInsets.fromLTRB(48, 40, 48, 36),
          child: Column(
            crossAxisAlignment: CrossAxisAlignment.start,
            children: [
              AppBrand(foreground: paper, fontSize: 24),
              Expanded(
                child: Align(
                  alignment: Alignment.centerLeft,
                  child: SingleChildScrollView(
                    padding: const EdgeInsets.symmetric(vertical: 32),
                    child: Column(
                      crossAxisAlignment: CrossAxisAlignment.start,
                      children: [
                        Container(width: 36, height: 3, color: AppTheme.clay),
                        const SizedBox(height: 24),
                        Text(
                          'A quieter way\nto see a doctor.',
                          style: theme.textTheme.displayLarge?.copyWith(
                            color: paper,
                            fontSize: 46,
                            height: 1.04,
                            letterSpacing: -1.1,
                          ),
                        ),
                        const SizedBox(height: 24),
                        Text(
                          'Appointments, requests and clinic updates, '
                          'gathered in one calm place.',
                          style: theme.textTheme.bodyLarge?.copyWith(
                            color: paper.withValues(alpha: 0.78),
                          ),
                        ),
                      ],
                    ),
                  ),
                ),
              ),
            ],
          ),
        ),
      ),
    );
  }
}
