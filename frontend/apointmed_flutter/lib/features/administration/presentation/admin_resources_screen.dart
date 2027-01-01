import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../../../app/theme/app_tokens.dart';
import '../../../core/errors/api_exception.dart';
import '../../../core/widgets/app_button.dart';
import '../../../core/widgets/app_card.dart';
import '../../../core/widgets/app_form_sheet.dart';
import '../../../core/widgets/app_responsive_frame.dart';
import '../../../core/widgets/app_state_widgets.dart';
import '../../../core/widgets/app_text_field.dart';
import '../../resources/data/resource_providers.dart';

class AdminResourcesScreen extends ConsumerWidget {
  const AdminResourcesScreen({super.key});

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final theme = Theme.of(context);
    final tokens = context.tokens;
    final resources = ref.watch(resourcesProvider);
    final types = ref.watch(resourceTypesProvider);
    final error = resources.error ?? types.error;
    return Scaffold(
      appBar: AppBar(title: const Text('Resources')),
      body: error != null
          ? AppErrorState(
              message: error is ApiException
                  ? error.message
                  : "We couldn't load resources. Try again.",
              onRetry: () {
                ref.invalidate(resourcesProvider);
                ref.invalidate(resourceTypesProvider);
              },
            )
          : !resources.hasValue || !types.hasValue
          ? const AppLoadingIndicator(label: 'Loading resources')
          : ListView(
              padding: EdgeInsets.all(tokens.space16),
              children: [
                AppResponsiveFrame(
                  child: Column(
                    crossAxisAlignment: CrossAxisAlignment.stretch,
                    children: [
                      Row(
                        children: [
                          Expanded(
                            child: AppButton(
                              label: 'Add resource',
                              icon: Icons.add,
                              onPressed: () => showAppFormSheet<void>(
                                context,
                                title: 'Add resource',
                                child: const _AddResourceForm(),
                              ),
                            ),
                          ),
                          SizedBox(width: tokens.space12),
                          Expanded(
                            child: AppButton(
                              label: 'Add type',
                              variant: AppButtonVariant.secondary,
                              onPressed: () => showAppFormSheet<void>(
                                context,
                                title: 'Add resource type',
                                child: const _AddResourceTypeForm(),
                              ),
                            ),
                          ),
                        ],
                      ),
                      SizedBox(height: tokens.space24),
                      Text('Resource types', style: theme.textTheme.titleLarge),
                      SizedBox(height: tokens.space12),
                      if (types.requireValue.isEmpty)
                        Text(
                          'No resource types yet.',
                          style: theme.textTheme.bodyMedium,
                        )
                      else
                        Wrap(
                          spacing: tokens.space8,
                          runSpacing: tokens.space8,
                          children: [
                            for (final type in types.requireValue)
                              Chip(label: Text(type.name)),
                          ],
                        ),
                      SizedBox(height: tokens.space24),
                      Text('Resources', style: theme.textTheme.titleLarge),
                      SizedBox(height: tokens.space12),
                      if (resources.requireValue.isEmpty)
                        const AppEmptyState(
                          icon: Icons.meeting_room_outlined,
                          title: 'No resources yet',
                          message: 'Add rooms or equipment that bookings need.',
                        )
                      else
                        for (final resource in resources.requireValue)
                          Padding(
                            padding: EdgeInsets.only(bottom: tokens.space12),
                            child: AppCard(
                              child: Column(
                                crossAxisAlignment: CrossAxisAlignment.start,
                                children: [
                                  Text(
                                    resource.name,
                                    style: theme.textTheme.titleMedium,
                                  ),
                                  SizedBox(height: tokens.space4),
                                  Text(
                                    '${resource.resourceTypeName} · '
                                    'capacity ${resource.capacity}'
                                    '${resource.isActive ? '' : ' · Inactive'}',
                                    style: theme.textTheme.bodyMedium?.copyWith(
                                      color: theme.colorScheme.onSurfaceVariant,
                                    ),
                                  ),
                                ],
                              ),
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

class _AddResourceTypeForm extends ConsumerStatefulWidget {
  const _AddResourceTypeForm();

  @override
  ConsumerState<_AddResourceTypeForm> createState() =>
      _AddResourceTypeFormState();
}

class _AddResourceTypeFormState extends ConsumerState<_AddResourceTypeForm> {
  final _name = TextEditingController();
  final _description = TextEditingController();
  bool _busy = false;
  String? _error;

  @override
  void dispose() {
    _name.dispose();
    _description.dispose();
    super.dispose();
  }

  Future<void> _submit() async {
    if (_name.text.trim().isEmpty) {
      setState(() => _error = 'Enter a resource type name.');
      return;
    }
    setState(() {
      _busy = true;
      _error = null;
    });
    try {
      await ref
          .read(resourceRepositoryProvider)
          .createType(name: _name.text, description: _description.text);
      ref.invalidate(resourceTypesProvider);
      if (mounted) {
        Navigator.of(context).pop();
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
    final tokens = context.tokens;
    return Column(
      crossAxisAlignment: CrossAxisAlignment.stretch,
      children: [
        if (_error != null) ...[
          AppErrorBanner(message: _error!),
          SizedBox(height: tokens.space12),
        ],
        AppTextField(label: 'Name', controller: _name, enabled: !_busy),
        SizedBox(height: tokens.space12),
        AppTextField(
          label: 'Description',
          controller: _description,
          enabled: !_busy,
        ),
        SizedBox(height: tokens.space24),
        AppButton(
          label: 'Create type',
          onPressed: _busy ? null : _submit,
          isLoading: _busy,
          expand: true,
        ),
        SizedBox(height: tokens.space8),
      ],
    );
  }
}

class _AddResourceForm extends ConsumerStatefulWidget {
  const _AddResourceForm();

  @override
  ConsumerState<_AddResourceForm> createState() => _AddResourceFormState();
}

class _AddResourceFormState extends ConsumerState<_AddResourceForm> {
  final _name = TextEditingController();
  final _capacity = TextEditingController(text: '1');
  String? _typeId;
  bool _busy = false;
  String? _error;

  @override
  void dispose() {
    _name.dispose();
    _capacity.dispose();
    super.dispose();
  }

  Future<void> _submit() async {
    final typeId = _typeId;
    if (typeId == null || _name.text.trim().isEmpty) {
      setState(() => _error = 'Choose a type and enter a name.');
      return;
    }
    final capacity = int.tryParse(_capacity.text.trim());
    if (capacity == null || capacity < 1) {
      setState(() => _error = 'Enter a capacity of 1 or more.');
      return;
    }
    setState(() {
      _busy = true;
      _error = null;
    });
    try {
      await ref
          .read(resourceRepositoryProvider)
          .createResource(
            resourceTypeId: typeId,
            name: _name.text,
            capacity: capacity,
          );
      ref.invalidate(resourcesProvider);
      if (mounted) {
        Navigator.of(context).pop();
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
    final tokens = context.tokens;
    final types = ref.watch(resourceTypesProvider);
    if (!types.hasValue) {
      return const AppLoadingIndicator(label: 'Loading types');
    }
    final activeTypes = types.requireValue
        .where((type) => type.isActive)
        .toList();
    return Column(
      crossAxisAlignment: CrossAxisAlignment.stretch,
      children: [
        if (_error != null) ...[
          AppErrorBanner(message: _error!),
          SizedBox(height: tokens.space12),
        ],
        DropdownButtonFormField<String>(
          initialValue: _typeId,
          decoration: const InputDecoration(labelText: 'Resource type'),
          items: [
            for (final type in activeTypes)
              DropdownMenuItem(value: type.id, child: Text(type.name)),
          ],
          onChanged: _busy ? null : (value) => setState(() => _typeId = value),
        ),
        SizedBox(height: tokens.space12),
        AppTextField(label: 'Name', controller: _name, enabled: !_busy),
        SizedBox(height: tokens.space12),
        AppTextField(
          label: 'Capacity',
          controller: _capacity,
          enabled: !_busy,
          keyboardType: TextInputType.number,
        ),
        SizedBox(height: tokens.space24),
        AppButton(
          label: 'Create resource',
          onPressed: _busy ? null : _submit,
          isLoading: _busy,
          expand: true,
        ),
        SizedBox(height: tokens.space8),
      ],
    );
  }
}
