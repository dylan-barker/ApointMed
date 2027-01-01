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

class AdminHolidaysScreen extends ConsumerStatefulWidget {
  const AdminHolidaysScreen({super.key});

  @override
  ConsumerState<AdminHolidaysScreen> createState() =>
      _AdminHolidaysScreenState();
}

class _AdminHolidaysScreenState extends ConsumerState<AdminHolidaysScreen> {
  bool _busy = false;
  String? _error;

  Future<void> _deactivate(ClinicHoliday holiday) async {
    setState(() {
      _busy = true;
      _error = null;
    });
    try {
      await ref
          .read(administrationRepositoryProvider)
          .deactivateHoliday(holiday.id);
      ref.invalidate(holidaysProvider);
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
    final holidays = ref.watch(holidaysProvider);
    return Scaffold(
      appBar: AppBar(title: const Text('Holidays')),
      body: holidays.when(
        loading: () => const AppLoadingIndicator(label: 'Loading holidays'),
        error: (error, _) => AppErrorState(
          message: error is ApiException
              ? error.message
              : "We couldn't load holidays. Try again.",
          onRetry: () => ref.invalidate(holidaysProvider),
        ),
        data: (holidays) => ListView(
          padding: EdgeInsets.all(tokens.space16),
          children: [
            AppResponsiveFrame(
              child: Column(
                crossAxisAlignment: CrossAxisAlignment.stretch,
                children: [
                  AppButton(
                    label: 'Add holiday',
                    icon: Icons.event_busy_outlined,
                    onPressed: () => showAppFormSheet<void>(
                      context,
                      title: 'Add holiday',
                      child: const _HolidayForm(),
                    ),
                    expand: true,
                  ),
                  if (_error != null) ...[
                    SizedBox(height: tokens.space16),
                    AppErrorBanner(message: _error!),
                  ],
                  SizedBox(height: tokens.space24),
                  if (holidays.isEmpty)
                    const AppEmptyState(
                      icon: Icons.event_busy_outlined,
                      title: 'No holidays yet',
                      message: 'Add days when the clinic is closed.',
                    )
                  else
                    for (final holiday in holidays)
                      Padding(
                        padding: EdgeInsets.only(bottom: tokens.space12),
                        child: AppCard(
                          child: Row(
                            children: [
                              Expanded(
                                child: Column(
                                  crossAxisAlignment: CrossAxisAlignment.start,
                                  children: [
                                    Text(
                                      holiday.name,
                                      style: theme.textTheme.titleMedium,
                                    ),
                                    SizedBox(height: tokens.space4),
                                    Text(
                                      '${holiday.date}'
                                      '${holiday.isActive ? '' : ' · Inactive'}',
                                      style: theme.textTheme.bodyMedium
                                          ?.copyWith(
                                            color: theme
                                                .colorScheme
                                                .onSurfaceVariant,
                                          ),
                                    ),
                                  ],
                                ),
                              ),
                              if (holiday.isActive)
                                TextButton(
                                  onPressed: _busy
                                      ? null
                                      : () => _deactivate(holiday),
                                  child: const Text('Deactivate'),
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

class _HolidayForm extends ConsumerStatefulWidget {
  const _HolidayForm();

  @override
  ConsumerState<_HolidayForm> createState() => _HolidayFormState();
}

class _HolidayFormState extends ConsumerState<_HolidayForm> {
  final _date = TextEditingController();
  final _name = TextEditingController();
  bool _busy = false;
  String? _error;

  @override
  void dispose() {
    _date.dispose();
    _name.dispose();
    super.dispose();
  }

  Future<void> _submit() async {
    final date = _date.text.trim();
    if (!RegExp(r'^\d{4}-\d{2}-\d{2}$').hasMatch(date) ||
        DateTime.tryParse(date) == null) {
      setState(() => _error = 'Use a date like 2027-01-01.');
      return;
    }
    if (_name.text.trim().isEmpty) {
      setState(() => _error = 'Enter a name.');
      return;
    }
    setState(() {
      _busy = true;
      _error = null;
    });
    try {
      await ref
          .read(administrationRepositoryProvider)
          .createHoliday(date: date, name: _name.text);
      ref.invalidate(holidaysProvider);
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
          label: 'Date',
          hintText: '2027-01-01',
          controller: _date,
          enabled: !_busy,
        ),
        SizedBox(height: tokens.space12),
        AppTextField(label: 'Name', controller: _name, enabled: !_busy),
        SizedBox(height: tokens.space24),
        AppButton(
          label: 'Add holiday',
          onPressed: _busy ? null : _submit,
          isLoading: _busy,
          expand: true,
        ),
        SizedBox(height: tokens.space8),
      ],
    );
  }
}
