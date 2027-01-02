import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../../../../app/theme/app_tokens.dart';
import '../../../../core/errors/api_exception.dart';
import '../../../../core/widgets/app_card.dart';
import '../../../../core/widgets/app_responsive_frame.dart';
import '../../../../core/widgets/app_state_widgets.dart';
import '../auth_controller.dart';

class SplashScreen extends ConsumerWidget {
  const SplashScreen({super.key});

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final theme = Theme.of(context);
    final tokens = context.tokens;
    final auth = ref.watch(authControllerProvider);

    final failureMessage = auth.when(
      data: (state) => state.hasFailure ? state.message : null,
      error: (error, _) => error is ApiException
          ? error.message
          : 'Something went wrong. Try again.',
      loading: () => null,
    );

    if (failureMessage != null) {
      return Scaffold(
        body: SafeArea(
          child: AppResponsiveFrame(
            maxWidth: tokens.formMaxWidth,
            child: AppErrorState(
              title: "We couldn't restore your session",
              message: failureMessage,
              onRetry: () {
                ref.read(authControllerProvider.notifier).retryBootstrap();
              },
            ),
          ),
        ),
      );
    }

    return Scaffold(
      body: SafeArea(
        child: AppResponsiveFrame(
          maxWidth: tokens.formMaxWidth,
          child: Semantics(
            label: 'Checking your session',
            liveRegion: true,
            child: ExcludeSemantics(
              child: Column(
                mainAxisAlignment: MainAxisAlignment.center,
                crossAxisAlignment: CrossAxisAlignment.stretch,
                children: [
                  Wrap(
                    alignment: WrapAlignment.center,
                    crossAxisAlignment: WrapCrossAlignment.center,
                    children: [
                      Container(
                        width: tokens.space48,
                        height: tokens.space48,
                        decoration: BoxDecoration(
                          color: theme.colorScheme.primaryContainer,
                          borderRadius: BorderRadius.circular(
                            tokens.radiusControl,
                          ),
                        ),
                        child: Icon(
                          Icons.medical_services_outlined,
                          color: theme.colorScheme.primary,
                          size: tokens.iconRegular,
                        ),
                      ),
                      SizedBox(width: tokens.space12),
                      Text(
                        'AppointMed',
                        style: theme.textTheme.headlineMedium?.copyWith(
                          color: theme.colorScheme.primary,
                        ),
                      ),
                    ],
                  ),
                  SizedBox(height: tokens.space32),
                  AppCard(
                    child: Column(
                      crossAxisAlignment: CrossAxisAlignment.start,
                      children: [
                        AppSkeletonBox(
                          width: tokens.space48 * 3,
                          height: tokens.space24,
                        ),
                        SizedBox(height: tokens.space16),
                        AppSkeletonBox(
                          width: double.infinity,
                          height: tokens.space16,
                        ),
                        SizedBox(height: tokens.space8),
                        AppSkeletonBox(
                          width: tokens.space48 * 4,
                          height: tokens.space16,
                        ),
                      ],
                    ),
                  ),
                ],
              ),
            ),
          ),
        ),
      ),
    );
  }
}
