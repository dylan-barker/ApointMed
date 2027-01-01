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
import '../data/administration_providers.dart';
import '../domain/administration_models.dart';

class AdminUsersScreen extends ConsumerStatefulWidget {
  const AdminUsersScreen({super.key});

  @override
  ConsumerState<AdminUsersScreen> createState() => _AdminUsersScreenState();
}

class _AdminUsersScreenState extends ConsumerState<AdminUsersScreen> {
  bool _busy = false;
  String? _error;

  Future<void> _setActive(AdminUser user, bool isActive) async {
    setState(() {
      _busy = true;
      _error = null;
    });
    try {
      await ref
          .read(administrationRepositoryProvider)
          .updateUser(
            id: user.id,
            email: user.email,
            firstName: user.firstName,
            lastName: user.lastName,
            phoneNumber: user.phoneNumber,
            isActive: isActive,
          );
      ref.invalidate(adminUsersProvider);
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
    final users = ref.watch(adminUsersProvider);
    return Scaffold(
      appBar: AppBar(title: const Text('Users')),
      body: users.when(
        loading: () => const AppLoadingIndicator(label: 'Loading users'),
        error: (error, _) => AppErrorState(
          message: error is ApiException
              ? error.message
              : "We couldn't load users. Try again.",
          onRetry: () => ref.invalidate(adminUsersProvider),
        ),
        data: (users) => ListView(
          padding: EdgeInsets.all(tokens.space16),
          children: [
            AppResponsiveFrame(
              child: Column(
                crossAxisAlignment: CrossAxisAlignment.stretch,
                children: [
                  AppButton(
                    label: 'Add administrator',
                    icon: Icons.person_add_outlined,
                    onPressed: () => showAppFormSheet<void>(
                      context,
                      title: 'Add administrator',
                      child: const _UserForm(),
                    ),
                    expand: true,
                  ),
                  if (_error != null) ...[
                    SizedBox(height: tokens.space16),
                    AppErrorBanner(message: _error!),
                  ],
                  SizedBox(height: tokens.space24),
                  if (users.isEmpty)
                    const AppEmptyState(
                      icon: Icons.people_outline,
                      title: 'No users yet',
                      message: 'User accounts will appear here.',
                    )
                  else
                    for (final user in users)
                      Padding(
                        padding: EdgeInsets.only(bottom: tokens.space12),
                        child: AppCard(
                          child: Row(
                            crossAxisAlignment: CrossAxisAlignment.start,
                            children: [
                              Expanded(
                                child: Column(
                                  crossAxisAlignment: CrossAxisAlignment.start,
                                  children: [
                                    Text(
                                      user.fullName,
                                      style: theme.textTheme.titleMedium,
                                    ),
                                    SizedBox(height: tokens.space4),
                                    Text(
                                      user.email,
                                      style: theme.textTheme.bodyMedium,
                                    ),
                                    SizedBox(height: tokens.space4),
                                    Text(
                                      '${user.roles.join(', ')}'
                                      '${user.isActive ? '' : ' · Inactive'}',
                                      style: theme.textTheme.bodySmall
                                          ?.copyWith(
                                            color: theme
                                                .colorScheme
                                                .onSurfaceVariant,
                                          ),
                                    ),
                                  ],
                                ),
                              ),
                              Column(
                                crossAxisAlignment: CrossAxisAlignment.end,
                                children: [
                                  TextButton(
                                    onPressed: _busy
                                        ? null
                                        : () => showAppFormSheet<void>(
                                            context,
                                            title: 'Edit user',
                                            child: _UserForm(user: user),
                                          ),
                                    child: const Text('Edit'),
                                  ),
                                  TextButton(
                                    onPressed: _busy
                                        ? null
                                        : () =>
                                              _setActive(user, !user.isActive),
                                    child: Text(
                                      user.isActive
                                          ? 'Deactivate'
                                          : 'Reactivate',
                                    ),
                                  ),
                                ],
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
      ),
    );
  }
}

class _UserForm extends ConsumerStatefulWidget {
  const _UserForm({this.user});

  final AdminUser? user;

  @override
  ConsumerState<_UserForm> createState() => _UserFormState();
}

class _UserFormState extends ConsumerState<_UserForm> {
  late final TextEditingController _email;
  late final TextEditingController _firstName;
  late final TextEditingController _lastName;
  late final TextEditingController _phone;
  final _password = TextEditingController();
  late bool _isActive;
  bool _busy = false;
  String? _error;

  bool get _creating => widget.user == null;

  @override
  void initState() {
    super.initState();
    final user = widget.user;
    _email = TextEditingController(text: user?.email ?? '');
    _firstName = TextEditingController(text: user?.firstName ?? '');
    _lastName = TextEditingController(text: user?.lastName ?? '');
    _phone = TextEditingController(text: user?.phoneNumber ?? '');
    _isActive = user?.isActive ?? true;
  }

  @override
  void dispose() {
    _email.dispose();
    _firstName.dispose();
    _lastName.dispose();
    _phone.dispose();
    _password.dispose();
    super.dispose();
  }

  Future<void> _submit() async {
    if (_email.text.trim().isEmpty ||
        _firstName.text.trim().isEmpty ||
        _lastName.text.trim().isEmpty ||
        (_creating && _password.text.isEmpty)) {
      setState(() => _error = 'Fill in every required field.');
      return;
    }
    setState(() {
      _busy = true;
      _error = null;
    });
    try {
      final repository = ref.read(administrationRepositoryProvider);
      if (_creating) {
        await repository.createAdministrator(
          email: _email.text,
          password: _password.text,
          firstName: _firstName.text,
          lastName: _lastName.text,
          phoneNumber: _phone.text,
        );
      } else {
        await repository.updateUser(
          id: widget.user!.id,
          email: _email.text,
          firstName: _firstName.text,
          lastName: _lastName.text,
          phoneNumber: _phone.text,
          isActive: _isActive,
        );
      }
      ref.invalidate(adminUsersProvider);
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
        AppTextField(
          label: 'Email',
          controller: _email,
          enabled: !_busy,
          keyboardType: TextInputType.emailAddress,
        ),
        if (_creating) ...[
          SizedBox(height: tokens.space12),
          AppTextField(
            label: 'Temporary password',
            controller: _password,
            enabled: !_busy,
            obscureText: true,
            helperText:
                'At least 12 characters with upper, lower, digit and symbol.',
          ),
        ],
        SizedBox(height: tokens.space12),
        AppTextField(
          label: 'First name',
          controller: _firstName,
          enabled: !_busy,
        ),
        SizedBox(height: tokens.space12),
        AppTextField(
          label: 'Last name',
          controller: _lastName,
          enabled: !_busy,
        ),
        SizedBox(height: tokens.space12),
        AppTextField(
          label: 'Phone number',
          controller: _phone,
          enabled: !_busy,
          keyboardType: TextInputType.phone,
        ),
        if (!_creating) ...[
          SizedBox(height: tokens.space8),
          SwitchListTile(
            contentPadding: EdgeInsets.zero,
            title: const Text('Active'),
            subtitle: const Text('Inactive users cannot sign in.'),
            value: _isActive,
            onChanged: _busy
                ? null
                : (value) => setState(() => _isActive = value),
          ),
        ],
        SizedBox(height: tokens.space24),
        AppButton(
          label: _creating ? 'Create administrator' : 'Save changes',
          onPressed: _busy ? null : _submit,
          isLoading: _busy,
          expand: true,
        ),
        SizedBox(height: tokens.space8),
      ],
    );
  }
}
