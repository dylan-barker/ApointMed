import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../../../app/theme/app_tokens.dart';
import '../../../core/widgets/app_responsive_frame.dart';
import '../../authentication/presentation/auth_controller.dart';

class DoctorScheduleScreen extends ConsumerWidget {
  const DoctorScheduleScreen({super.key});

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final theme = Theme.of(context);
    final tokens = context.tokens;
    final user = ref.watch(authControllerProvider).value?.user;

    return SingleChildScrollView(
      child: AppResponsiveFrame(
        child: Column(
          crossAxisAlignment: CrossAxisAlignment.stretch,
          children: [
            SizedBox(height: tokens.space24),
            Text("Today's schedule", style: theme.textTheme.headlineMedium),
            SizedBox(height: tokens.space8),
            Text(
              'Welcome, Dr ${user?.lastName ?? ''}'.trim(),
              style: theme.textTheme.bodyMedium?.copyWith(
                color: theme.colorScheme.onSurfaceVariant,
              ),
            ),
            SizedBox(height: tokens.space24),
            Text(
              'No appointments scheduled',
              style: theme.textTheme.titleLarge,
            ),
            SizedBox(height: tokens.space8),
            Text(
              'Pending requests and today\'s confirmed appointments will '
              'appear here in time order.',
              style: theme.textTheme.bodyMedium?.copyWith(
                color: theme.colorScheme.onSurfaceVariant,
              ),
            ),
            SizedBox(height: tokens.space32),
          ],
        ),
      ),
    );
  }
}
