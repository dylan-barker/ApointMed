import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';

import '../../../app/router/app_routes.dart';
import '../../../app/theme/app_tokens.dart';
import '../../../core/errors/api_exception.dart';
import '../../../core/widgets/app_button.dart';
import '../../../core/widgets/app_card.dart';
import '../../../core/widgets/app_confirm_dialog.dart';
import '../../../core/widgets/app_state_widgets.dart';
import '../../authentication/presentation/auth_controller.dart';
import '../../authentication/domain/app_role.dart';
import '../data/privacy_providers.dart';
import '../domain/privacy_request.dart';

class PrivacyRequestsScreen extends ConsumerStatefulWidget {
  const PrivacyRequestsScreen({super.key});

  @override
  ConsumerState<PrivacyRequestsScreen> createState() =>
      _PrivacyRequestsScreenState();
}

class _PrivacyRequestsScreenState extends ConsumerState<PrivacyRequestsScreen> {
  bool _submitting = false;
  String? _bannerError;

  Future<void> _submit(PrivacyRequestType type) async {
    if (type == PrivacyRequestType.deletion) {
      final confirmed = await showAppConfirmDialog(
        context,
        title: 'Request account deletion?',
        message:
            'The clinic will review the request and contact you. Booking and '
            'audit records that must be kept by law may remain.',
        confirmLabel: 'Request deletion',
        destructive: true,
      );
      if (!confirmed || !mounted) {
        return;
      }
    }

    setState(() {
      _submitting = true;
      _bannerError = null;
    });
    try {
      await ref.read(privacyRepositoryProvider).submit(type);
      ref.invalidate(myPrivacyRequestsProvider);
      if (!mounted) {
        return;
      }
      ScaffoldMessenger.of(context).showSnackBar(
        const SnackBar(content: Text('Privacy request submitted.')),
      );
    } on ApiException catch (error) {
      if (mounted) {
        setState(() => _bannerError = error.message);
      }
    } catch (_) {
      if (mounted) {
        setState(() => _bannerError = 'Something went wrong. Try again.');
      }
    } finally {
      if (mounted) {
        setState(() => _submitting = false);
      }
    }
  }

  @override
  Widget build(BuildContext context) {
    final theme = Theme.of(context);
    final tokens = context.tokens;
    final user = ref.watch(authControllerProvider).value?.user;
    final requests = ref.watch(myPrivacyRequestsProvider);
    final fallbackHome = user == null
        ? AppRoutes.login
        : AppRoutes.accountForRole(user.primaryRole ?? AppRole.patient);

    return Scaffold(
      appBar: AppBar(
        title: const Text('Privacy and your data'),
        leading: IconButton(
          tooltip: 'Back',
          icon: const Icon(Icons.arrow_back),
          onPressed: () =>
              context.canPop() ? context.pop() : context.go(fallbackHome),
        ),
      ),
      body: SingleChildScrollView(
        padding: EdgeInsets.all(tokens.space24),
        child: ConstrainedBox(
          constraints: BoxConstraints(maxWidth: tokens.formMaxWidth),
          child: Column(
            crossAxisAlignment: CrossAxisAlignment.stretch,
            children: [
              Text(
                'Use this page to ask for a copy of your information or for '
                'your account to be deleted. The clinic will handle the request '
                'under its privacy procedure.',
                style: theme.textTheme.bodyMedium,
              ),
              SizedBox(height: tokens.space16),
              if (_bannerError != null) ...[
                AppErrorBanner(message: _bannerError!),
                SizedBox(height: tokens.space16),
              ],
              AppButton(
                label: 'Request data access',
                icon: Icons.download_outlined,
                isLoading: _submitting,
                onPressed: _submitting
                    ? null
                    : () => _submit(PrivacyRequestType.access),
                expand: true,
              ),
              SizedBox(height: tokens.space8),
              AppButton(
                label: 'Request account deletion',
                icon: Icons.delete_outline,
                variant: AppButtonVariant.destructive,
                isLoading: _submitting,
                onPressed: _submitting
                    ? null
                    : () => _submit(PrivacyRequestType.deletion),
                expand: true,
              ),
              SizedBox(height: tokens.space8),
              AppButton(
                label: 'Read the privacy notice',
                icon: Icons.policy_outlined,
                variant: AppButtonVariant.secondary,
                onPressed: () => context.push(AppRoutes.privacyNotice),
                expand: true,
              ),
              SizedBox(height: tokens.space24),
              Text('Your requests', style: theme.textTheme.titleLarge),
              SizedBox(height: tokens.space12),
              requests.when(
                loading: () => const AppLoadingIndicator(
                  label: 'Loading privacy requests',
                ),
                error: (error, _) => AppErrorState(
                  message: error is ApiException
                      ? error.message
                      : "We couldn't load your privacy requests.",
                  onRetry: () => ref.invalidate(myPrivacyRequestsProvider),
                ),
                data: (items) => items.isEmpty
                    ? const AppEmptyState(
                        icon: Icons.privacy_tip_outlined,
                        title: 'No requests yet',
                        message:
                            'Requests you submit will appear here with their '
                            'status.',
                      )
                    : Column(
                        crossAxisAlignment: CrossAxisAlignment.stretch,
                        children: [
                          for (final item in items) ...[
                            _RequestCard(item: item),
                            SizedBox(height: tokens.space8),
                          ],
                        ],
                      ),
              ),
            ],
          ),
        ),
      ),
    );
  }
}

class _RequestCard extends StatelessWidget {
  const _RequestCard({required this.item});

  final PrivacyRequestItem item;

  @override
  Widget build(BuildContext context) {
    final theme = Theme.of(context);
    final tokens = context.tokens;
    final created = item.createdAtUtc.toLocal();
    final date =
        '${created.year.toString().padLeft(4, '0')}-'
        '${created.month.toString().padLeft(2, '0')}-'
        '${created.day.toString().padLeft(2, '0')}';
    return AppCard(
      child: Column(
        crossAxisAlignment: CrossAxisAlignment.start,
        children: [
          Text(
            '${item.type.label} request',
            style: theme.textTheme.titleMedium,
          ),
          SizedBox(height: tokens.space4),
          Text(
            '${item.status.label} · submitted $date',
            style: theme.textTheme.bodySmall?.copyWith(
              color: theme.colorScheme.onSurfaceVariant,
            ),
          ),
          if (item.resolution != null && item.resolution!.isNotEmpty) ...[
            SizedBox(height: tokens.space8),
            Text(item.resolution!, style: theme.textTheme.bodyMedium),
          ],
        ],
      ),
    );
  }
}
