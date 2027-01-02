import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';

import '../../../../app/router/app_routes.dart';
import '../../../../app/theme/app_tokens.dart';
import '../../../../core/errors/api_exception.dart';
import '../../../../core/widgets/app_button.dart';
import '../../../../core/widgets/app_state_widgets.dart';
import '../../../../core/widgets/app_text_field.dart';
import '../api_form_errors.dart';
import '../auth_controller.dart';
import '../auth_validators.dart';
import '../widgets/auth_links.dart';
import '../widgets/auth_scaffold.dart';

class RegisterScreen extends ConsumerStatefulWidget {
  const RegisterScreen({super.key});

  @override
  ConsumerState<RegisterScreen> createState() => _RegisterScreenState();
}

class _RegisterScreenState extends ConsumerState<RegisterScreen> {
  final _formKey = GlobalKey<FormState>();
  final _firstNameController = TextEditingController();
  final _lastNameController = TextEditingController();
  final _emailController = TextEditingController();
  final _passwordController = TextEditingController();
  final _confirmPasswordController = TextEditingController();

  bool _consent = false;
  bool _isSubmitting = false;
  String? _bannerError;
  Map<String, String> _fieldErrors = const {};

  @override
  void dispose() {
    _firstNameController.dispose();
    _lastNameController.dispose();
    _emailController.dispose();
    _passwordController.dispose();
    _confirmPasswordController.dispose();
    super.dispose();
  }

  void _clearFieldError(String field) {
    if (!_fieldErrors.containsKey(field)) {
      return;
    }
    setState(() {
      _fieldErrors = Map.of(_fieldErrors)..remove(field);
    });
  }

  Future<void> _submit() async {
    FocusScope.of(context).unfocus();
    if (!(_formKey.currentState?.validate() ?? false)) {
      return;
    }

    setState(() {
      _isSubmitting = true;
      _bannerError = null;
      _fieldErrors = const {};
    });

    try {
      await ref
          .read(authControllerProvider.notifier)
          .register(
            firstName: _firstNameController.text,
            lastName: _lastNameController.text,
            email: _emailController.text,
            password: _passwordController.text,
            privacyConsent: _consent,
          );
    } on ApiException catch (error) {
      if (!mounted) {
        return;
      }
      final mapped = ApiFormErrors.fromException(
        error,
        knownFields: const {
          'firstname',
          'lastname',
          'email',
          'password',
          'privacyconsent',
        },
      );
      setState(() {
        _bannerError = mapped.banner;
        _fieldErrors = mapped.fields;
      });
      _formKey.currentState?.validate();
    } catch (_) {
      if (!mounted) {
        return;
      }
      setState(() {
        _bannerError = 'Something went wrong. Try again.';
      });
    } finally {
      if (mounted) {
        setState(() => _isSubmitting = false);
      }
    }
  }

  @override
  Widget build(BuildContext context) {
    final theme = Theme.of(context);
    final tokens = context.tokens;

    return AuthScaffold(
      title: 'Create your account',
      subtitle: 'Register as a patient to book appointments.',
      onBack: _isSubmitting ? null : () => context.go('/login'),
      footer: AuthFooterLink(
        prompt: 'Already have an account?',
        actionLabel: 'Sign in',
        onPressed: _isSubmitting ? null : () => context.go('/login'),
      ),
      child: Form(
        key: _formKey,
        child: Column(
          crossAxisAlignment: CrossAxisAlignment.stretch,
          children: [
            if (_bannerError != null) ...[
              AppErrorBanner(message: _bannerError!),
              SizedBox(height: tokens.space16),
            ],
            AppTextField(
              label: 'First name',
              controller: _firstNameController,
              enabled: !_isSubmitting,
              textInputAction: TextInputAction.next,
              autofillHints: const [AutofillHints.givenName],
              validator: (value) =>
                  AuthValidators.requiredName(value, 'first name'),
              externalError: _fieldErrors['firstname'],
              onChanged: (_) => _clearFieldError('firstname'),
            ),
            SizedBox(height: tokens.space16),
            AppTextField(
              label: 'Last name',
              controller: _lastNameController,
              enabled: !_isSubmitting,
              textInputAction: TextInputAction.next,
              autofillHints: const [AutofillHints.familyName],
              validator: (value) =>
                  AuthValidators.requiredName(value, 'last name'),
              externalError: _fieldErrors['lastname'],
              onChanged: (_) => _clearFieldError('lastname'),
            ),
            SizedBox(height: tokens.space16),
            AppTextField(
              label: 'Email',
              hintText: 'you@example.com',
              controller: _emailController,
              enabled: !_isSubmitting,
              keyboardType: TextInputType.emailAddress,
              textInputAction: TextInputAction.next,
              autofillHints: const [AutofillHints.email],
              validator: AuthValidators.email,
              externalError: _fieldErrors['email'],
              onChanged: (_) => _clearFieldError('email'),
            ),
            SizedBox(height: tokens.space16),
            AppTextField(
              label: 'Password',
              controller: _passwordController,
              enabled: !_isSubmitting,
              obscureText: true,
              helperText: 'At least 12 characters, with upper and lower case, a number and a symbol.',
              textInputAction: TextInputAction.next,
              autofillHints: const [AutofillHints.newPassword],
              validator: AuthValidators.newPassword,
              externalError: _fieldErrors['password'],
              onChanged: (_) => _clearFieldError('password'),
            ),
            SizedBox(height: tokens.space16),
            AppTextField(
              label: 'Confirm password',
              controller: _confirmPasswordController,
              enabled: !_isSubmitting,
              obscureText: true,
              textInputAction: TextInputAction.done,
              validator: (value) => AuthValidators.confirmPassword(
                value,
                _passwordController.text,
              ),
              onFieldSubmitted: (_) {
                if (!_isSubmitting) {
                  _submit();
                }
              },
            ),
            SizedBox(height: tokens.space16),
            FormField<bool>(
              initialValue: false,
              validator: (value) {
                if (value != true) {
                  return 'Privacy consent is required to register.';
                }
                return _fieldErrors['privacyconsent'];
              },
              builder: (field) {
                final error = field.errorText ?? _fieldErrors['privacyconsent'];
                return Column(
                  crossAxisAlignment: CrossAxisAlignment.start,
                  children: [
                    Row(
                      crossAxisAlignment: CrossAxisAlignment.start,
                      children: [
                        SizedBox(
                          width: tokens.minTouchTarget,
                          height: tokens.minTouchTarget,
                          child: Checkbox(
                            value: _consent,
                            onChanged: _isSubmitting
                                ? null
                                : (value) {
                                    setState(() {
                                      _consent = value ?? false;
                                      _fieldErrors = Map.of(_fieldErrors)
                                        ..remove('privacyconsent');
                                    });
                                    field.didChange(_consent);
                                  },
                          ),
                        ),
                        SizedBox(width: tokens.space8),
                        Expanded(
                          child: Padding(
                            padding: EdgeInsets.only(top: tokens.space12),
                            child: Text(
                              'I consent to AppointMed processing my personal '
                              'information as described in the privacy notice.',
                              style: theme.textTheme.bodyMedium,
                            ),
                          ),
                        ),
                      ],
                    ),
                    if (error != null) ...[
                      SizedBox(height: tokens.space4),
                      Row(
                        crossAxisAlignment: CrossAxisAlignment.start,
                        children: [
                          Icon(
                            Icons.error_outline,
                            size: tokens.iconSmall,
                            color: theme.colorScheme.error,
                          ),
                          SizedBox(width: tokens.space4),
                          Expanded(
                            child: Text(
                              error,
                              style: theme.textTheme.bodySmall?.copyWith(
                                color: theme.colorScheme.error,
                              ),
                            ),
                          ),
                        ],
                      ),
                    ],
                  ],
                );
              },
            ),
            Align(
              alignment: Alignment.centerLeft,
              child: TextButton.icon(
                onPressed: _isSubmitting
                    ? null
                    : () => context.push(AppRoutes.privacyNotice),
                icon: const Icon(Icons.policy_outlined),
                label: const Text('Read the privacy notice'),
              ),
            ),
            SizedBox(height: tokens.space24),
            AppButton(
              label: 'Create account',
              isLoading: _isSubmitting,
              onPressed: _isSubmitting ? null : _submit,
              expand: true,
            ),
          ],
        ),
      ),
    );
  }
}
