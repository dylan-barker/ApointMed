import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';

import '../../../app/router/app_routes.dart';
import '../../../app/theme/app_tokens.dart';
import '../../../core/errors/api_exception.dart';
import '../../../core/widgets/app_button.dart';
import '../../../core/widgets/app_responsive_frame.dart';
import '../../../core/widgets/app_state_widgets.dart';
import '../../../core/widgets/app_text_field.dart';
import '../../authentication/presentation/api_form_errors.dart';
import '../../authentication/presentation/auth_validators.dart';
import '../data/customer_providers.dart';
import '../domain/customer_profile.dart';

class PatientProfileScreen extends ConsumerWidget {
  const PatientProfileScreen({super.key});

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final tokens = context.tokens;
    final profile = ref.watch(patientProfileProvider);
    return profile.when(
      loading: () => const AppLoadingIndicator(label: 'Loading profile'),
      error: (error, _) => AppErrorState(
        message: error is ApiException
            ? error.message
            : "We couldn't load your profile.",
        onRetry: () => ref.invalidate(patientProfileProvider),
      ),
      data: (profile) => SingleChildScrollView(
        child: AppResponsiveFrame(
          maxWidth: tokens.formMaxWidth,
          child: Padding(
            padding: EdgeInsets.symmetric(vertical: tokens.space24),
            child: _ProfileForm(key: ValueKey(profile.id), profile: profile),
          ),
        ),
      ),
    );
  }
}

class _ProfileForm extends ConsumerStatefulWidget {
  const _ProfileForm({super.key, required this.profile});

  final CustomerProfile profile;

  @override
  ConsumerState<_ProfileForm> createState() => _ProfileFormState();
}

class _ProfileFormState extends ConsumerState<_ProfileForm> {
  final _formKey = GlobalKey<FormState>();
  late final TextEditingController _firstName;
  late final TextEditingController _lastName;
  late final TextEditingController _email;
  late final TextEditingController _phone;
  bool _saving = false;
  bool _saved = false;
  String? _bannerError;
  Map<String, String> _fieldErrors = const {};

  @override
  void initState() {
    super.initState();
    _firstName = TextEditingController(text: widget.profile.firstName);
    _lastName = TextEditingController(text: widget.profile.lastName);
    _email = TextEditingController(text: widget.profile.email);
    _phone = TextEditingController(text: widget.profile.phoneNumber ?? '');
  }

  @override
  void dispose() {
    _firstName.dispose();
    _lastName.dispose();
    _email.dispose();
    _phone.dispose();
    super.dispose();
  }

  Future<void> _save() async {
    FocusScope.of(context).unfocus();
    setState(() {
      _saved = false;
      _bannerError = null;
      _fieldErrors = const {};
    });
    if (!(_formKey.currentState?.validate() ?? false)) {
      return;
    }
    setState(() => _saving = true);
    try {
      await ref
          .read(patientProfileProvider.notifier)
          .saveProfile(
            email: _email.text,
            firstName: _firstName.text,
            lastName: _lastName.text,
            phoneNumber: _phone.text,
          );
      if (!mounted) {
        return;
      }
      setState(() => _saved = true);
    } on ApiException catch (error) {
      if (!mounted) {
        return;
      }
      final mapped = ApiFormErrors.fromException(
        error,
        knownFields: const {'email', 'firstname', 'lastname', 'phonenumber'},
      );
      setState(() {
        _bannerError = mapped.banner;
        _fieldErrors = mapped.fields;
      });
    } catch (_) {
      if (!mounted) {
        return;
      }
      setState(() => _bannerError = 'Something went wrong. Try again.');
    } finally {
      if (mounted) {
        setState(() => _saving = false);
      }
    }
  }

  @override
  Widget build(BuildContext context) {
    final theme = Theme.of(context);
    final tokens = context.tokens;
    return Form(
      key: _formKey,
      child: Column(
        crossAxisAlignment: CrossAxisAlignment.stretch,
        children: [
          Text('Your profile', style: theme.textTheme.headlineMedium),
          SizedBox(height: tokens.space8),
          Text(
            'These details are used for your appointments.',
            style: theme.textTheme.bodyMedium?.copyWith(
              color: theme.colorScheme.onSurfaceVariant,
            ),
          ),
          SizedBox(height: tokens.space24),
          if (_bannerError != null) ...[
            AppErrorBanner(message: _bannerError!),
            SizedBox(height: tokens.space16),
          ],
          if (_saved) ...[
            const AppSuccessBanner(message: 'Profile updated.'),
            SizedBox(height: tokens.space16),
          ],
          AppTextField(
            label: 'First name',
            controller: _firstName,
            enabled: !_saving,
            validator: (value) =>
                AuthValidators.requiredName(value, 'first name'),
            externalError: _fieldErrors['firstname'],
          ),
          SizedBox(height: tokens.space16),
          AppTextField(
            label: 'Last name',
            controller: _lastName,
            enabled: !_saving,
            validator: (value) =>
                AuthValidators.requiredName(value, 'last name'),
            externalError: _fieldErrors['lastname'],
          ),
          SizedBox(height: tokens.space16),
          AppTextField(
            label: 'Email',
            controller: _email,
            enabled: !_saving,
            keyboardType: TextInputType.emailAddress,
            validator: AuthValidators.email,
            externalError: _fieldErrors['email'],
          ),
          SizedBox(height: tokens.space16),
          AppTextField(
            label: 'Phone number',
            controller: _phone,
            enabled: !_saving,
            keyboardType: TextInputType.phone,
            validator: (value) {
              final text = value?.trim() ?? '';
              if (text.length > 32) {
                return 'Phone number is too long.';
              }
              return null;
            },
            externalError: _fieldErrors['phonenumber'],
          ),
          SizedBox(height: tokens.space24),
          AppButton(
            label: 'Save changes',
            onPressed: _save,
            isLoading: _saving,
            expand: true,
          ),
          SizedBox(height: tokens.space12),
          AppButton(
            label: 'Privacy and data requests',
            icon: Icons.privacy_tip_outlined,
            variant: AppButtonVariant.secondary,
            onPressed: () => context.push(AppRoutes.privacy),
            expand: true,
          ),
        ],
      ),
    );
  }
}
