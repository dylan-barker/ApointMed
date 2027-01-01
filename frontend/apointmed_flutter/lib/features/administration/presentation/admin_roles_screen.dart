import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../../../app/theme/app_tokens.dart';
import '../../../core/errors/api_exception.dart';
import '../../../core/widgets/app_button.dart';
import '../../../core/widgets/app_card.dart';
import '../../../core/widgets/app_responsive_frame.dart';
import '../../../core/widgets/app_state_widgets.dart';
import '../data/administration_providers.dart';
import '../domain/administration_models.dart';

class AdminRolesScreen extends ConsumerWidget {
  const AdminRolesScreen({super.key});

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final tokens = context.tokens;
    final roles = ref.watch(adminRolesProvider);
    final permissions = ref.watch(adminPermissionsProvider);
    final error = roles.error ?? permissions.error;
    return Scaffold(
      appBar: AppBar(title: const Text('Roles & permissions')),
      body: error != null
          ? AppErrorState(
              message: error is ApiException
                  ? error.message
                  : "We couldn't load roles. Try again.",
              onRetry: () {
                ref.invalidate(adminRolesProvider);
                ref.invalidate(adminPermissionsProvider);
              },
            )
          : !roles.hasValue || !permissions.hasValue
          ? const AppLoadingIndicator(label: 'Loading roles')
          : ListView(
              padding: EdgeInsets.all(tokens.space16),
              children: [
                AppResponsiveFrame(
                  child: Column(
                    crossAxisAlignment: CrossAxisAlignment.stretch,
                    children: [
                      for (final role in roles.requireValue)
                        Padding(
                          padding: EdgeInsets.only(bottom: tokens.space16),
                          child: _RoleEditor(
                            key: ValueKey(role.id),
                            role: role,
                            catalog: permissions.requireValue,
                          ),
                        ),
                    ],
                  ),
                ),
              ],
            ),
    );
  }
}

class _RoleEditor extends ConsumerStatefulWidget {
  const _RoleEditor({super.key, required this.role, required this.catalog});

  final AdminRole role;
  final List<AdminPermission> catalog;

  @override
  ConsumerState<_RoleEditor> createState() => _RoleEditorState();
}

class _RoleEditorState extends ConsumerState<_RoleEditor> {
  late final Set<String> _selected;
  bool _busy = false;
  String? _error;

  @override
  void initState() {
    super.initState();
    _selected = widget.role.permissions
        .map((permission) => permission.name)
        .toSet();
  }

  bool _isLocked(AdminPermission permission) =>
      widget.role.name == 'Administrator' &&
      (permission.name == 'users.manage' || permission.name == 'roles.manage');

  Future<void> _save() async {
    setState(() {
      _busy = true;
      _error = null;
    });
    try {
      await ref
          .read(administrationRepositoryProvider)
          .updateRolePermissions(
            roleId: widget.role.id,
            permissions: _selected.toList(growable: false),
          );
      ref.invalidate(adminRolesProvider);
      if (mounted) {
        ScaffoldMessenger.of(context).showSnackBar(
          SnackBar(content: Text('${widget.role.name} permissions saved.')),
        );
      }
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
    return AppCard(
      child: Column(
        crossAxisAlignment: CrossAxisAlignment.stretch,
        children: [
          Text(widget.role.name, style: theme.textTheme.titleLarge),
          SizedBox(height: tokens.space8),
          if (_error != null) ...[
            AppErrorBanner(message: _error!),
            SizedBox(height: tokens.space8),
          ],
          for (final permission in widget.catalog)
            Material(
              type: MaterialType.transparency,
              child: CheckboxListTile(
                contentPadding: EdgeInsets.zero,
                dense: true,
                controlAffinity: ListTileControlAffinity.leading,
                title: Text(permission.name),
                subtitle: Text(permission.description),
                value: _selected.contains(permission.name),
                onChanged: _busy || _isLocked(permission)
                    ? null
                    : (checked) {
                        setState(() {
                          if (checked ?? false) {
                            _selected.add(permission.name);
                          } else {
                            _selected.remove(permission.name);
                          }
                        });
                      },
              ),
            ),
          SizedBox(height: tokens.space12),
          AppButton(
            label: 'Save ${widget.role.name.toLowerCase()} permissions',
            onPressed: _busy ? null : _save,
            isLoading: _busy,
            expand: true,
          ),
        ],
      ),
    );
  }
}
