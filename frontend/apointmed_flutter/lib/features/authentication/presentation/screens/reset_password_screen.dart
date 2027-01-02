import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';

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

class ResetPasswordScreen extends ConsumerStatefulWidget {
  const ResetPasswordScreen({super.key, this.email, this.token});

  final String? email;
  final String? token;

  @override
  ConsumerState<ResetPasswordScreen> createState() =>
      _ResetPasswordScreenState();
}

class _ResetPasswordScreenState extends ConsumerState<ResetPasswordScreen> {
  final _formKey = GlobalKey<FormState>();
  final _newPasswordController = TextEditingController();
  final _confirmPasswordController = TextEditingController();

  bool _isSubmitting = false;
  bool _complete = false;
  String? _bannerError;
  bool _invalidToken = false;
  Map<String, String> _fieldErrors = const {};

  String? get _email => widget.email?.trim();
  String? get _token => widget.token?.trim();

  bool get _hasValidLink =>
      (_email ?? '').isNotEmpty && (_token ?? '').isNotEmpty;

  @override
  void dispose() {
    _newPasswordController.dispose();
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
      _invalidToken = false;
      _fieldErrors = const {};
    });

    try {
      await ref
          .read(authControllerProvider.notifier)
          .resetPassword(
            email: _email!,
            token: _token!,
            newPassword: _newPasswordController.text,
          );
      if (!mounted) {
        return;
      }
      setState(() => _complete = true);
    } on ApiException catch (error) {
      if (!mounted) {
        return;
      }
      final mapped = ApiFormErrors.fromException(
        error,
        knownFields: const {'newpassword'},
      );
      setState(() {
        _bannerError = mapped.banner;
        _fieldErrors = mapped.fields;
        _invalidToken = error.code == 'invalid_reset_token';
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

    if (!_hasValidLink) {
      return AuthScaffold(
        title: 'Reset password',
        subtitle: 'Set a new password for your AppointMed account.',
        onBack: () => context.go('/login'),
        child: AuthResultView(
          icon: Icons.link_off_outlined,
          title: 'This reset link is incomplete',
          message: 'Request a new password reset email to continue.',
          actionLabel: 'Request a new link',
          onAction: () => context.go('/forgot-password'),
        ),
      );
    }

    return AuthScaffold(
      title: _complete ? 'Password updated' : 'Choose a new password',
      subtitle: _complete ? null : 'For ${_email!}',
      onBack: _isSubmitting ? null : () => context.go('/login'),
      footer: AuthFooterLink(
        prompt: 'Back to',
        actionLabel: 'Sign in',
        onPressed: _isSubmitting ? null : () => context.go('/login'),
      ),
      child: _complete
          ? AuthResultView(
              icon: Icons.check_circle_outline,
              title: 'Your password has been changed',
              message: 'Sign in with your new password.',
              actionLabel: 'Sign in',
              onAction: () => context.go('/login'),
            )
          : Form(
              key: _formKey,
              child: Column(
                crossAxisAlignment: CrossAxisAlignment.stretch,
                children: [
                  if (_bannerError != null) ...[
                    AppErrorBanner(message: _bannerError!),
                    if (_invalidToken) ...[
                      SizedBox(height: tokens.space8),
                      Align(
                        alignment: Alignment.centerLeft,
                        child: TextButton(
                          onPressed: () => context.go('/forgot-password'),
                          child: const Text('Request a new link'),
                        ),
                      ),
                    ],
                    SizedBox(height: tokens.space16),
                  ],
                  AppTextField(
                    label: 'New password',
                    controller: _newPasswordController,
                    enabled: !_isSubmitting,
                    obscureText: true,
                    helperText: 'At least 12 characters, with upper and lower case, a number and a symbol.',
                    textInputAction: TextInputAction.next,
                    autofillHints: const [AutofillHints.newPassword],
                    validator: AuthValidators.newPassword,
                    externalError:
                        _fieldErrors['newpassword'] ?? _fieldErrors['password'],
                    onChanged: (_) {
                      _clearFieldError('newpassword');
                      _clearFieldError('password');
                    },
                  ),
                  SizedBox(height: tokens.space16),
                  AppTextField(
                    label: 'Confirm new password',
                    controller: _confirmPasswordController,
                    enabled: !_isSubmitting,
                    obscureText: true,
                    textInputAction: TextInputAction.done,
                    validator: (value) => AuthValidators.confirmPassword(
                      value,
                      _newPasswordController.text,
                    ),
                    onFieldSubmitted: (_) {
                      if (!_isSubmitting) {
                        _submit();
                      }
                    },
                  ),
                  SizedBox(height: tokens.space24),
                  AppButton(
                    label: 'Update password',
                    isLoading: _isSubmitting,
                    onPressed: _isSubmitting ? null : _submit,
                    expand: true,
                  ),
                  SizedBox(height: tokens.space8),
                  Text(
                    'Signing in on other devices will be needed again.',
                    textAlign: TextAlign.center,
                    style: theme.textTheme.bodySmall,
                  ),
                ],
              ),
            ),
    );
  }
}
