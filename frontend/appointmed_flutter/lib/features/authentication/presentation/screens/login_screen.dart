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

class LoginScreen extends ConsumerStatefulWidget {
  const LoginScreen({super.key});

  @override
  ConsumerState<LoginScreen> createState() => _LoginScreenState();
}

class _LoginScreenState extends ConsumerState<LoginScreen> {
  final _formKey = GlobalKey<FormState>();
  final _emailController = TextEditingController();
  final _passwordController = TextEditingController();

  bool _isSubmitting = false;
  String? _bannerError;
  Map<String, String> _fieldErrors = const {};

  @override
  void dispose() {
    _emailController.dispose();
    _passwordController.dispose();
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
          .login(
            email: _emailController.text,
            password: _passwordController.text,
          );
    } on ApiException catch (error) {
      if (!mounted) {
        return;
      }
      final mapped = ApiFormErrors.fromException(
        error,
        knownFields: const {'email', 'password'},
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
    final tokens = context.tokens;

    return AuthScaffold(
      title: 'Sign in',
      subtitle: 'Welcome back. Sign in to manage your appointments.',
      footer: AuthFooterLink(
        prompt: 'New to AppointMed?',
        actionLabel: 'Create account',
        onPressed: _isSubmitting ? null : () => context.go('/register'),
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
              label: 'Email',
              hintText: 'you@example.com',
              controller: _emailController,
              enabled: !_isSubmitting,
              keyboardType: TextInputType.emailAddress,
              textInputAction: TextInputAction.next,
              autofillHints: const [
                AutofillHints.username,
                AutofillHints.email,
              ],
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
              textInputAction: TextInputAction.done,
              autofillHints: const [AutofillHints.password],
              validator: AuthValidators.loginPassword,
              externalError: _fieldErrors['password'],
              onChanged: (_) => _clearFieldError('password'),
              onFieldSubmitted: (_) {
                if (!_isSubmitting) {
                  _submit();
                }
              },
            ),
            SizedBox(height: tokens.space8),
            Align(
              alignment: Alignment.centerRight,
              child: TextButton(
                onPressed: _isSubmitting
                    ? null
                    : () => context.go('/forgot-password'),
                child: const Text('Forgot password?'),
              ),
            ),
            SizedBox(height: tokens.space16),
            AppButton(
              label: 'Sign in',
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
