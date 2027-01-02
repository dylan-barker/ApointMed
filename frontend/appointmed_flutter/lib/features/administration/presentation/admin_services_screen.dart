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
import '../../authentication/presentation/api_form_errors.dart';
import '../../clinic/data/clinic_directory_provider.dart';
import '../../doctors/data/doctor_providers.dart';
import '../../resources/data/resource_providers.dart';
import '../../services/data/service_providers.dart';

class AdminServicesScreen extends ConsumerWidget {
  const AdminServicesScreen({super.key});

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final theme = Theme.of(context);
    final tokens = context.tokens;
    final services = ref.watch(servicesProvider);
    return Scaffold(
      appBar: AppBar(title: const Text('Services')),
      body: services.when(
        loading: () => const AppLoadingIndicator(label: 'Loading services'),
        error: (error, _) => AppErrorState(
          message: error is ApiException
              ? error.message
              : "We couldn't load services. Try again.",
          onRetry: () => ref.invalidate(servicesProvider),
        ),
        data: (services) => ListView(
          padding: EdgeInsets.all(tokens.space16),
          children: [
            AppResponsiveFrame(
              child: Column(
                crossAxisAlignment: CrossAxisAlignment.stretch,
                children: [
                  AppButton(
                    label: 'Add service',
                    icon: Icons.add,
                    onPressed: () => showAppFormSheet<void>(
                      context,
                      title: 'Add service',
                      child: const _AddServiceForm(),
                    ),
                    expand: true,
                  ),
                  SizedBox(height: tokens.space16),
                  if (services.isEmpty)
                    const AppEmptyState(
                      icon: Icons.list_alt_outlined,
                      title: 'No services yet',
                      message: 'Add a service to let patients book it.',
                    )
                  else
                    for (final service in services)
                      Padding(
                        padding: EdgeInsets.only(bottom: tokens.space12),
                        child: AppCard(
                          child: Column(
                            crossAxisAlignment: CrossAxisAlignment.start,
                            children: [
                              Text(
                                service.name,
                                style: theme.textTheme.titleMedium,
                              ),
                              SizedBox(height: tokens.space4),
                              Text(
                                '${service.durationMinutes} minutes · '
                                'R ${service.price.toStringAsFixed(2)}'
                                '${service.isActive ? '' : ' · Inactive'}',
                                style: theme.textTheme.bodyMedium?.copyWith(
                                  color: theme.colorScheme.onSurfaceVariant,
                                ),
                              ),
                              if (service.doctors.isNotEmpty) ...[
                                SizedBox(height: tokens.space8),
                                Text(
                                  service.doctors
                                      .map((doctor) => doctor.fullName)
                                      .join(', '),
                                  style: theme.textTheme.bodySmall,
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

class _AddServiceForm extends ConsumerStatefulWidget {
  const _AddServiceForm();

  @override
  ConsumerState<_AddServiceForm> createState() => _AddServiceFormState();
}

class _AddServiceFormState extends ConsumerState<_AddServiceForm> {
  final _formKey = GlobalKey<FormState>();
  final _name = TextEditingController();
  final _description = TextEditingController();
  final _duration = TextEditingController();
  final _price = TextEditingController();
  final _resourceTypeIds = <String>{};
  final _doctorIds = <String>{};
  bool _busy = false;
  String? _error;
  Map<String, String> _fieldErrors = const {};

  @override
  void dispose() {
    _name.dispose();
    _description.dispose();
    _duration.dispose();
    _price.dispose();
    super.dispose();
  }

  Future<void> _submit() async {
    FocusScope.of(context).unfocus();
    setState(() {
      _error = null;
      _fieldErrors = const {};
    });
    if (!(_formKey.currentState?.validate() ?? false)) {
      return;
    }
    setState(() => _busy = true);
    try {
      await ref
          .read(serviceRepositoryProvider)
          .create(
            name: _name.text,
            description: _description.text,
            durationMinutes: int.parse(_duration.text.trim()),
            price: double.parse(_price.text.trim()),
            requiredResourceTypeIds: _resourceTypeIds.toList(),
            doctorIds: _doctorIds.toList(),
          );
      ref.invalidate(servicesProvider);
      ref.invalidate(doctorsProvider);
      ref.invalidate(clinicDirectoryProvider);
      if (mounted) {
        Navigator.of(context).pop();
      }
    } on ApiException catch (error) {
      if (!mounted) {
        return;
      }
      final mapped = ApiFormErrors.fromException(
        error,
        knownFields: const {'name', 'description', 'durationminutes', 'price'},
      );
      setState(() {
        _error = mapped.banner;
        _fieldErrors = mapped.fields;
      });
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
    final resourceTypes = ref.watch(resourceTypesProvider);
    final doctors = ref.watch(doctorsProvider);
    if (!resourceTypes.hasValue || !doctors.hasValue) {
      if (resourceTypes.hasError || doctors.hasError) {
        return AppErrorState(
          message: "We couldn't load resource types and doctors.",
          onRetry: () {
            ref.invalidate(resourceTypesProvider);
            ref.invalidate(doctorsProvider);
          },
        );
      }
      return const AppLoadingIndicator(label: 'Loading options');
    }
    return Form(
      key: _formKey,
      child: Column(
        crossAxisAlignment: CrossAxisAlignment.stretch,
        children: [
          if (_error != null) ...[
            AppErrorBanner(message: _error!),
            SizedBox(height: tokens.space12),
          ],
          AppTextField(
            label: 'Name',
            controller: _name,
            enabled: !_busy,
            externalError: _fieldErrors['name'],
            validator: (value) => (value?.trim().isEmpty ?? true)
                ? 'Enter a service name.'
                : null,
          ),
          SizedBox(height: tokens.space12),
          AppTextField(
            label: 'Description',
            controller: _description,
            enabled: !_busy,
            externalError: _fieldErrors['description'],
          ),
          SizedBox(height: tokens.space12),
          AppTextField(
            label: 'Duration in minutes',
            controller: _duration,
            enabled: !_busy,
            keyboardType: TextInputType.number,
            externalError: _fieldErrors['durationminutes'],
            validator: (value) {
              final minutes = int.tryParse(value?.trim() ?? '');
              if (minutes == null || minutes < 1) {
                return 'Enter a duration of at least 1 minute.';
              }
              return null;
            },
          ),
          SizedBox(height: tokens.space12),
          AppTextField(
            label: 'Price',
            controller: _price,
            enabled: !_busy,
            keyboardType: const TextInputType.numberWithOptions(decimal: true),
            externalError: _fieldErrors['price'],
            validator: (value) {
              final price = double.tryParse(value?.trim() ?? '');
              if (price == null || price < 0) {
                return 'Enter a price of 0 or more.';
              }
              return null;
            },
          ),
          SizedBox(height: tokens.space16),
          Text(
            'Required resources',
            style: Theme.of(context).textTheme.labelLarge,
          ),
          SizedBox(height: tokens.space8),
          Wrap(
            spacing: tokens.space8,
            runSpacing: tokens.space8,
            children: [
              for (final type in resourceTypes.requireValue.where(
                (t) => t.isActive,
              ))
                FilterChip(
                  label: Text(type.name),
                  selected: _resourceTypeIds.contains(type.id),
                  onSelected: _busy
                      ? null
                      : (selected) => setState(() {
                          if (selected) {
                            _resourceTypeIds.add(type.id);
                          } else {
                            _resourceTypeIds.remove(type.id);
                          }
                        }),
                ),
            ],
          ),
          SizedBox(height: tokens.space16),
          Text(
            'Doctors offering this service',
            style: Theme.of(context).textTheme.labelLarge,
          ),
          SizedBox(height: tokens.space8),
          Wrap(
            spacing: tokens.space8,
            runSpacing: tokens.space8,
            children: [
              for (final doctor in doctors.requireValue.where(
                (d) => d.isActive,
              ))
                FilterChip(
                  label: Text(doctor.fullName),
                  selected: _doctorIds.contains(doctor.id),
                  onSelected: _busy
                      ? null
                      : (selected) => setState(() {
                          if (selected) {
                            _doctorIds.add(doctor.id);
                          } else {
                            _doctorIds.remove(doctor.id);
                          }
                        }),
                ),
            ],
          ),
          SizedBox(height: tokens.space24),
          AppButton(
            label: 'Create service',
            onPressed: _busy ? null : _submit,
            isLoading: _busy,
            expand: true,
          ),
          SizedBox(height: tokens.space8),
        ],
      ),
    );
  }
}
