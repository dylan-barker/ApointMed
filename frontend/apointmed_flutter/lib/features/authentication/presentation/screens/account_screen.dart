import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';

import '../../../../app/router/app_routes.dart';
import '../../../../app/theme/app_theme.dart';
import '../../../../app/theme/app_tokens.dart';
import '../../../../app/theme/theme_mode_controller.dart';
import '../../../../core/widgets/app_button.dart';
import '../../../../core/widgets/app_card.dart';
import '../../../../core/widgets/app_responsive_frame.dart';
import '../auth_controller.dart';
import '../widgets/sign_out_dialog.dart';

class AccountScreen extends ConsumerWidget {
  const AccountScreen({super.key});

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final theme = Theme.of(context);
    final tokens = context.tokens;
    final user = ref.watch(authControllerProvider).value?.user;
    if (user == null) {
      return const SizedBox.shrink();
    }
    final themeMode = ref.watch(themeModeProvider);

    return SingleChildScrollView(
      child: AppResponsiveFrame(
        maxWidth: tokens.formMaxWidth,
        child: Column(
          crossAxisAlignment: CrossAxisAlignment.stretch,
          children: [
            SizedBox(height: tokens.space24),
            AppCard(
              child: Row(
                children: [
                  Container(
                    width: 72,
                    height: 72,
                    alignment: Alignment.center,
                    decoration: BoxDecoration(
                      color: AppTheme.pine,
                      borderRadius: BorderRadius.circular(2),
                      border: Border.all(color: AppTheme.clay, width: 2),
                    ),
                    child: Text(
                      user.initials,
                      style: theme.textTheme.headlineMedium?.copyWith(
                        color: AppTheme.paperOnPine,
                      ),
                    ),
                  ),
                  SizedBox(width: tokens.space16),
                  Expanded(
                    child: Column(
                      crossAxisAlignment: CrossAxisAlignment.start,
                      children: [
                        Text(
                          user.displayName,
                          style: theme.textTheme.titleLarge,
                        ),
                        SizedBox(height: tokens.space4),
                        Text(
                          user.email,
                          style: theme.textTheme.bodyMedium?.copyWith(
                            color: theme.colorScheme.onSurfaceVariant,
                          ),
                        ),
                        if (user.roles.isNotEmpty) ...[
                          SizedBox(height: tokens.space12),
                          Wrap(
                            spacing: tokens.space8,
                            runSpacing: tokens.space8,
                            children: [
                              for (final role in user.roles)
                                Container(
                                  padding: EdgeInsets.symmetric(
                                    horizontal: tokens.space12,
                                    vertical: tokens.space4,
                                  ),
                                  decoration: BoxDecoration(
                                    color: theme.colorScheme.primaryContainer,
                                    borderRadius: BorderRadius.circular(
                                      tokens.radiusPill,
                                    ),
                                  ),
                                  child: Text(
                                    role.apiValue,
                                    style: theme.textTheme.labelMedium
                                        ?.copyWith(
                                          color: theme
                                              .colorScheme
                                              .onPrimaryContainer,
                                        ),
                                  ),
                                ),
                            ],
                          ),
                        ],
                      ],
                    ),
                  ),
                ],
              ),
            ),
            SizedBox(height: tokens.space24),
            Text('Appearance', style: theme.textTheme.titleLarge),
            SizedBox(height: tokens.space12),
            AppCard(
              child: Wrap(
                spacing: tokens.space8,
                runSpacing: tokens.space8,
                children: [
                  _ThemeChoice(
                    label: 'System',
                    mode: ThemeMode.system,
                    selected: themeMode == ThemeMode.system,
                    onSelected: () => ref
                        .read(themeModeProvider.notifier)
                        .setMode(ThemeMode.system),
                  ),
                  _ThemeChoice(
                    label: 'Light',
                    mode: ThemeMode.light,
                    selected: themeMode == ThemeMode.light,
                    onSelected: () => ref
                        .read(themeModeProvider.notifier)
                        .setMode(ThemeMode.light),
                  ),
                  _ThemeChoice(
                    label: 'Dark',
                    mode: ThemeMode.dark,
                    selected: themeMode == ThemeMode.dark,
                    onSelected: () => ref
                        .read(themeModeProvider.notifier)
                        .setMode(ThemeMode.dark),
                  ),
                ],
              ),
            ),
            SizedBox(height: tokens.space24),
            AppButton(
              label: 'Privacy and data requests',
              icon: Icons.privacy_tip_outlined,
              variant: AppButtonVariant.secondary,
              onPressed: () => context.push(AppRoutes.privacy),
              expand: true,
            ),
            SizedBox(height: tokens.space12),
            AppButton(
              label: 'Sign out',
              icon: Icons.logout,
              variant: AppButtonVariant.destructive,
              onPressed: () => signOutWithConfirmation(context, ref),
              expand: true,
            ),
            SizedBox(height: tokens.space32),
          ],
        ),
      ),
    );
  }
}

class _ThemeChoice extends StatelessWidget {
  const _ThemeChoice({
    required this.label,
    required this.mode,
    required this.selected,
    required this.onSelected,
  });

  final String label;
  final ThemeMode mode;
  final bool selected;
  final VoidCallback onSelected;

  @override
  Widget build(BuildContext context) {
    return ChoiceChip(
      label: Text(label),
      selected: selected,
      onSelected: (_) => onSelected(),
    );
  }
}
