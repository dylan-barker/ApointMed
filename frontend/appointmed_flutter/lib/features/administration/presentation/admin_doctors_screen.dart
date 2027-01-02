import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../../../app/theme/app_tokens.dart';
import '../../../core/errors/api_exception.dart';
import '../../../core/widgets/app_button.dart';
import '../../../core/widgets/app_form_sheet.dart';
import '../../../core/widgets/app_responsive_frame.dart';
import '../../../core/widgets/app_state_widgets.dart';
import '../../../core/widgets/app_text_field.dart';
import '../../authentication/presentation/api_form_errors.dart';
import '../../authentication/presentation/auth_validators.dart';
import '../../clinic/data/clinic_directory_provider.dart';
import '../../doctors/data/doctor_providers.dart';
import '../../doctors/presentation/widgets/doctor_card.dart';
import '../../services/data/service_providers.dart';

class AdminDoctorsScreen extends ConsumerWidget {
  const AdminDoctorsScreen({super.key});

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final tokens = context.tokens;
    final doctors = ref.watch(doctorsProvider);
    return Scaffold(
      appBar: AppBar(title: const Text('Doctors')),
      body: doctors.when(
        loading: () => const AppLoadingIndicator(label: 'Loading doctors'),
        error: (error, _) => AppErrorState(
          message: error is ApiException
              ? error.message
              : "We couldn't load doctors. Try again.",
          onRetry: () => ref.invalidate(doctorsProvider),
        ),
        data: (doctors) => ListView(
          padding: EdgeInsets.all(tokens.space16),
          children: [
            AppResponsiveFrame(
              child: Column(
                crossAxisAlignment: CrossAxisAlignment.stretch,
                children: [
                  AppButton(
                    label: 'Add doctor',
                    icon: Icons.person_add_alt,
                    onPressed: () => showAppFormSheet<void>(
                      context,
                      title: 'Add doctor',
                      child: const _AddDoctorForm(),
                    ),
                    expand: true,
                  ),
                  SizedBox(height: tokens.space16),
                  if (doctors.isEmpty)
                    const AppEmptyState(
                      icon: Icons.medical_services_outlined,
                      title: 'No doctors yet',
                      message: 'Add the first doctor to start taking bookings.',
                    )
                  else
                    for (final doctor in doctors)
                      Padding(
                        padding: EdgeInsets.only(bottom: tokens.space12),
                        child: DoctorCard(
                          doctor: doctor,
                          trailing: Text(
                            doctor.isActive ? 'Active' : 'Inactive',
                            style: Theme.of(context).textTheme.labelMedium,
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

class _AddDoctorForm extends ConsumerStatefulWidget {
  const _AddDoctorForm();

  @override
  ConsumerState<_AddDoctorForm> createState() => _AddDoctorFormState();
}

class _AddDoctorFormState extends ConsumerState<_AddDoctorForm> {
  final _formKey = GlobalKey<FormState>();
  final _firstName = TextEditingController();
  final _lastName = TextEditingController();
  final _email = TextEditingController();
  final _password = TextEditingController();
  final _phone = TextEditingController();
  final _practiceNumber = TextEditingController();
  final _bio = TextEditingController();
  final _capacity = TextEditingController(text: '1');
  final _specialtyIds = <String>{};
  final _serviceIds = <String>{};
  bool _busy = false;
  String? _error;
  Map<String, String> _fieldErrors = const {};

  @override
  void dispose() {
    _firstName.dispose();
    _lastName.dispose();
    _email.dispose();
    _password.dispose();
    _phone.dispose();
    _practiceNumber.dispose();
    _bio.dispose();
    _capacity.dispose();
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
          .read(doctorRepositoryProvider)
          .createDoctor(
            email: _email.text,
            password: _password.text,
            firstName: _firstName.text,
            lastName: _lastName.text,
            phoneNumber: _phone.text,
            practiceNumber: _practiceNumber.text,
            bio: _bio.text,
            capacity: int.parse(_capacity.text.trim()),
            specialtyIds: _specialtyIds.toList(),
            serviceIds: _serviceIds.toList(),
          );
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
        knownFields: const {
          'email',
          'password',
          'firstname',
          'lastname',
          'phonenumber',
          'practicenumber',
          'bio',
          'capacity',
        },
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
    final specialties = ref.watch(specialtiesProvider);
    final services = ref.watch(servicesProvider);
    if (!specialties.hasValue || !services.hasValue) {
      if (specialties.hasError || services.hasError) {
        return AppErrorState(
          message: "We couldn't load specialties and services.",
          onRetry: () {
            ref.invalidate(specialtiesProvider);
            ref.invalidate(servicesProvider);
          },
        );
      }
      return const AppLoadingIndicator(label: 'Loading options');
    }
    final specialtyList = specialties.requireValue;
    final serviceList = services.requireValue;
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
            label: 'First name',
            controller: _firstName,
            enabled: !_busy,
            externalError: _fieldErrors['firstname'],
            validator: (value) =>
                AuthValidators.requiredName(value, 'first name'),
          ),
          SizedBox(height: tokens.space12),
          AppTextField(
            label: 'Last name',
            controller: _lastName,
            enabled: !_busy,
            externalError: _fieldErrors['lastname'],
            validator: (value) =>
                AuthValidators.requiredName(value, 'last name'),
          ),
          SizedBox(height: tokens.space12),
          AppTextField(
            label: 'Email',
            controller: _email,
            enabled: !_busy,
            keyboardType: TextInputType.emailAddress,
            externalError: _fieldErrors['email'],
            validator: AuthValidators.email,
          ),
          SizedBox(height: tokens.space12),
          AppTextField(
            label: 'Temporary password',
            controller: _password,
            enabled: !_busy,
            obscureText: true,
            externalError: _fieldErrors['password'],
            validator: AuthValidators.newPassword,
          ),
          SizedBox(height: tokens.space12),
          AppTextField(
            label: 'Phone number',
            controller: _phone,
            enabled: !_busy,
            keyboardType: TextInputType.phone,
            externalError: _fieldErrors['phonenumber'],
          ),
          SizedBox(height: tokens.space12),
          AppTextField(
            label: 'Practice number',
            controller: _practiceNumber,
            enabled: !_busy,
            externalError: _fieldErrors['practicenumber'],
          ),
          SizedBox(height: tokens.space12),
          AppTextField(
            label: 'Capacity per slot',
            controller: _capacity,
            enabled: !_busy,
            keyboardType: TextInputType.number,
            externalError: _fieldErrors['capacity'],
            validator: (value) {
              final capacity = int.tryParse(value?.trim() ?? '');
              if (capacity == null || capacity < 1) {
                return 'Enter a capacity of 1 or more.';
              }
              return null;
            },
          ),
          SizedBox(height: tokens.space12),
          AppTextField(
            label: 'Bio',
            controller: _bio,
            enabled: !_busy,
            externalError: _fieldErrors['bio'],
          ),
          SizedBox(height: tokens.space16),
          Text('Specialties', style: Theme.of(context).textTheme.labelLarge),
          SizedBox(height: tokens.space8),
          Wrap(
            spacing: tokens.space8,
            runSpacing: tokens.space8,
            children: [
              for (final specialty in specialtyList)
                FilterChip(
                  label: Text(specialty.name),
                  selected: _specialtyIds.contains(specialty.id),
                  onSelected: _busy
                      ? null
                      : (selected) => setState(() {
                          if (selected) {
                            _specialtyIds.add(specialty.id);
                          } else {
                            _specialtyIds.remove(specialty.id);
                          }
                        }),
                ),
            ],
          ),
          SizedBox(height: tokens.space16),
          Text('Services', style: Theme.of(context).textTheme.labelLarge),
          SizedBox(height: tokens.space8),
          Wrap(
            spacing: tokens.space8,
            runSpacing: tokens.space8,
            children: [
              for (final service in serviceList.where((s) => s.isActive))
                FilterChip(
                  label: Text(service.name),
                  selected: _serviceIds.contains(service.id),
                  onSelected: _busy
                      ? null
                      : (selected) => setState(() {
                          if (selected) {
                            _serviceIds.add(service.id);
                          } else {
                            _serviceIds.remove(service.id);
                          }
                        }),
                ),
            ],
          ),
          SizedBox(height: tokens.space24),
          AppButton(
            label: 'Create doctor',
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
