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

class ForgotPasswordScreen extends ConsumerStatefulWidget {
  const ForgotPasswordScreen({super.key});

  @override
  ConsumerState<ForgotPasswordScreen> createState() =>
      _ForgotPasswordScreenState();
}

class _ForgotPasswordScreenState extends ConsumerState<ForgotPasswordScreen> {
  final _formKey = GlobalKey<FormState>();
  final _emailController = TextEditingController();

  bool _isSubmitting = false;
  bool _sent = false;
  String? _bannerError;
  Map<String, String> _fieldErrors = const {};

  @override
  void dispose() {
    _emailController.dispose();
    super.dispose();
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
          .forgotPassword(email: _emailController.text);
      if (!mounted) {
        return;
      }
      setState(() => _sent = true);
    } on ApiException catch (error) {
      if (!mounted) {
        return;
      }
      final mapped = ApiFormErrors.fromException(
        error,
        knownFields: const {'email'},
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
      title: 'Forgot password',
      subtitle: _sent
          ? null
          : 'Enter your email address and we will send you a reset link.',
      onBack: _isSubmitting ? null : () => context.go('/login'),
      footer: AuthFooterLink(
        prompt: 'Remembered your password?',
        actionLabel: 'Sign in',
        onPressed: _isSubmitting ? null : () => context.go('/login'),
      ),
      child: _sent
          ? AuthResultView(
              icon: Icons.mark_email_read_outlined,
              title: 'Check your email',
              message: "If an account exists for that email, we've sent a password reset link.",
              actionLabel: 'Back to sign in',
              onAction: () => context.go('/login'),
            )
          : Form(
              key: _formKey,
              child: Column(
                crossAxisAlignment: CrossAxisAlignment.stretch,
                children: [
                  if (_bannerError != null) ...[
                    AppErrorBanner(message: _bannerError!),
                    SizedBox(height: tokens.space16),
                  ],
                  AppTextField(
                    label: 'Email',
                    hintText: 'you@example.com',
                    controller: _emailController,
                    enabled: !_isSubmitting,
                    keyboardType: TextInputType.emailAddress,
                    textInputAction: TextInputAction.done,
                    autofillHints: const [AutofillHints.email],
                    validator: AuthValidators.email,
                    externalError: _fieldErrors['email'],
                    onChanged: (_) {
                      if (_fieldErrors.containsKey('email')) {
                        setState(() {
                          _fieldErrors = Map.of(_fieldErrors)..remove('email');
                        });
                      }
                    },
                    onFieldSubmitted: (_) {
                      if (!_isSubmitting) {
                        _submit();
                      }
                    },
                  ),
                  SizedBox(height: tokens.space24),
                  AppButton(
                    label: 'Send reset link',
                    isLoading: _isSubmitting,
                    onPressed: _isSubmitting ? null : _submit,
                    expand: true,
                  ),
                  SizedBox(height: tokens.space8),
                  Text(
                    'The link expires in 60 minutes.',
                    textAlign: TextAlign.center,
                    style: theme.textTheme.bodySmall,
                  ),
                ],
              ),
            ),
    );
  }
}
