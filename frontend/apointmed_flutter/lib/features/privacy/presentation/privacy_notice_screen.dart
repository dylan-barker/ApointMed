import 'package:flutter/material.dart';
import 'package:flutter/services.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';

import '../../../app/router/app_routes.dart';
import '../../../app/theme/app_tokens.dart';
import '../../authentication/domain/app_role.dart';
import '../../authentication/presentation/auth_controller.dart';

class PrivacyNoticeScreen extends ConsumerWidget {
  const PrivacyNoticeScreen({super.key});

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final theme = Theme.of(context);
    final tokens = context.tokens;
    final user = ref.watch(authControllerProvider).value?.user;
    final authenticatedHome = user == null
        ? AppRoutes.login
        : AppRoutes.homeForRole(user.primaryRole ?? AppRole.patient);

    return Scaffold(
      appBar: AppBar(
        title: const Text('Privacy notice'),
        leading: IconButton(
          tooltip: 'Back',
          icon: const Icon(Icons.arrow_back),
          onPressed: () =>
              context.canPop() ? context.pop() : context.go(authenticatedHome),
        ),
      ),
      body: FutureBuilder<String>(
        future: rootBundle.loadString('assets/privacy-notice.txt'),
        builder: (context, snapshot) {
          if (snapshot.hasError) {
            return Center(
              child: Padding(
                padding: EdgeInsets.all(tokens.space24),
                child: Text(
                  "We couldn't load the privacy notice.",
                  style: theme.textTheme.bodyMedium,
                ),
              ),
            );
          }
          if (!snapshot.hasData) {
            return const Center(child: CircularProgressIndicator());
          }
          return SingleChildScrollView(
            padding: EdgeInsets.all(tokens.space24),
            child: SelectionArea(
              child: Text(
                snapshot.data!,
                style: theme.textTheme.bodyMedium?.copyWith(height: 1.5),
              ),
            ),
          );
        },
      ),
    );
  }
}
