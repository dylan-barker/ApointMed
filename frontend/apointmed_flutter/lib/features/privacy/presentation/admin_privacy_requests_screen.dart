import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../../../app/theme/app_tokens.dart';
import '../../../core/errors/api_exception.dart';
import '../../../core/widgets/app_button.dart';
import '../../../core/widgets/app_card.dart';
import '../../../core/widgets/app_responsive_frame.dart';
import '../../../core/widgets/app_state_widgets.dart';
import '../data/privacy_providers.dart';
import '../domain/privacy_request.dart';

class AdminPrivacyRequestsScreen extends ConsumerStatefulWidget {
  const AdminPrivacyRequestsScreen({super.key});

  @override
  ConsumerState<AdminPrivacyRequestsScreen> createState() =>
      _AdminPrivacyRequestsScreenState();
}

class _AdminPrivacyRequestsScreenState
    extends ConsumerState<AdminPrivacyRequestsScreen> {
  bool _busy = false;
  String? _error;

  Future<void> _resolve(
    AdminPrivacyRequestItem item,
    PrivacyRequestStatus status,
  ) async {
    var resolutionNote = '';
    final resolution = await showDialog<String>(
      context: context,
      builder: (dialogContext) => AlertDialog(
        title: Text(
          status == PrivacyRequestStatus.completed
              ? 'Mark request complete?'
              : 'Reject request?',
        ),
        content: Column(
          mainAxisSize: MainAxisSize.min,
          crossAxisAlignment: CrossAxisAlignment.start,
          children: [
            Text(
              status == PrivacyRequestStatus.completed
                  ? 'Only mark complete after the privacy procedure has been '
                        'performed.'
                  : 'Record why the request was rejected.',
            ),
            const SizedBox(height: 12),
            TextField(
              onChanged: (value) => resolutionNote = value,
              maxLength: 2000,
              maxLines: 3,
              decoration: const InputDecoration(
                labelText: 'Resolution note (optional)',
              ),
            ),
          ],
        ),
        actions: [
          TextButton(
            onPressed: () => Navigator.of(dialogContext).pop(),
            child: const Text('Cancel'),
          ),
          FilledButton(
            onPressed: () => Navigator.of(dialogContext).pop(resolutionNote),
            child: const Text('Save'),
          ),
        ],
      ),
    );
    if (resolution == null || !mounted) {
      return;
    }

    setState(() {
      _busy = true;
      _error = null;
    });
    try {
      await ref
          .read(privacyRepositoryProvider)
          .resolve(id: item.id, status: status, resolution: resolution);
      ref.invalidate(adminPrivacyRequestsProvider);
    } on ApiException catch (error) {
      if (mounted) {
        setState(() => _error = error.message);
      }
    } catch (_) {
      if (mounted) {
        setState(() => _error = 'Something went wrong. Try again.');
      }
    } finally {
      if (mounted) {
        setState(() => _busy = false);
      }
    }
  }

  @override
  Widget build(BuildContext context) {
    final theme = Theme.of(context);
    final tokens = context.tokens;
    final requests = ref.watch(adminPrivacyRequestsProvider);

    return Scaffold(
      appBar: AppBar(
        title: const Text('Privacy requests'),
        actions: [
          IconButton(
            tooltip: 'Refresh',
            onPressed: _busy
                ? null
                : () => ref.invalidate(adminPrivacyRequestsProvider),
            icon: const Icon(Icons.refresh),
          ),
        ],
      ),
      body: requests.when(
        loading: () =>
            const AppLoadingIndicator(label: 'Loading privacy requests'),
        error: (error, _) => AppErrorState(
          message: error is ApiException
              ? error.message
              : "We couldn't load privacy requests.",
          onRetry: () => ref.invalidate(adminPrivacyRequestsProvider),
        ),
        data: (items) => ListView(
          padding: EdgeInsets.all(tokens.space16),
          children: [
            AppResponsiveFrame(
              child: Column(
                crossAxisAlignment: CrossAxisAlignment.stretch,
                children: [
                  Text(
                    'Review access and deletion requests. Complete a request '
                    'only after the clinic has carried out its privacy '
                    'procedure.',
                    style: theme.textTheme.bodyMedium,
                  ),
                  if (_error != null) ...[
                    SizedBox(height: tokens.space16),
                    AppErrorBanner(message: _error!),
                  ],
                  SizedBox(height: tokens.space16),
                  if (items.isEmpty)
                    const AppEmptyState(
                      icon: Icons.privacy_tip_outlined,
                      title: 'No privacy requests',
                      message: 'Patient requests will appear here.',
                    )
                  else
                    for (final item in items)
                      Padding(
                        padding: EdgeInsets.only(bottom: tokens.space12),
                        child: AppCard(
                          child: Column(
                            crossAxisAlignment: CrossAxisAlignment.start,
                            children: [
                              Text(
                                '${item.type.label} · ${item.status.label}',
                                style: theme.textTheme.titleMedium,
                              ),
                              SizedBox(height: tokens.space4),
                              Text(
                                '${item.fullName} (${item.email})',
                                style: theme.textTheme.bodyMedium,
                              ),
                              if (item.resolution != null &&
                                  item.resolution!.isNotEmpty) ...[
                                SizedBox(height: tokens.space8),
                                Text(
                                  item.resolution!,
                                  style: theme.textTheme.bodySmall,
                                ),
                              ],
                              if (item.status ==
                                  PrivacyRequestStatus.received) ...[
                                SizedBox(height: tokens.space12),
                                Wrap(
                                  spacing: tokens.space8,
                                  runSpacing: tokens.space8,
                                  children: [
                                    AppButton(
                                      label: 'Mark complete',
                                      onPressed: _busy
                                          ? null
                                          : () => _resolve(
                                              item,
                                              PrivacyRequestStatus.completed,
                                            ),
                                    ),
                                    AppButton(
                                      label: 'Reject',
                                      variant: AppButtonVariant.destructive,
                                      onPressed: _busy
                                          ? null
                                          : () => _resolve(
                                              item,
                                              PrivacyRequestStatus.rejected,
                                            ),
                                    ),
                                  ],
                                ),
                              ],
                            ],
                          ),
                        ),
                      ),
                ],
              ),
            ),
          ],
        ),
      ),
    );
  }
}
