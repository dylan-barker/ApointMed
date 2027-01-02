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
import '../../doctors/data/doctor_providers.dart';
import '../data/administration_providers.dart';
import '../domain/administration_models.dart';

class AdminScheduleExceptionsScreen extends ConsumerStatefulWidget {
  const AdminScheduleExceptionsScreen({super.key});

  @override
  ConsumerState<AdminScheduleExceptionsScreen> createState() =>
      _AdminScheduleExceptionsScreenState();
}

class _AdminScheduleExceptionsScreenState
    extends ConsumerState<AdminScheduleExceptionsScreen> {
  String? _doctorId;
  bool _busy = false;
  String? _error;

  Future<void> _delete(
    String doctorId,
    DoctorScheduleException exception,
  ) async {
    setState(() {
      _busy = true;
      _error = null;
    });
    try {
      await ref
          .read(administrationRepositoryProvider)
          .deleteScheduleException(doctorId: doctorId, id: exception.id);
      ref.invalidate(scheduleExceptionsProvider(doctorId));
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
    final doctors = ref.watch(doctorsProvider);
    return Scaffold(
      appBar: AppBar(title: const Text('Schedule exceptions')),
      body: doctors.when(
        loading: () => const AppLoadingIndicator(label: 'Loading doctors'),
        error: (error, _) => AppErrorState(
          message: error is ApiException
              ? error.message
              : "We couldn't load doctors. Try again.",
          onRetry: () => ref.invalidate(doctorsProvider),
        ),
        data: (doctors) {
          if (doctors.isEmpty) {
            return const AppEmptyState(
              icon: Icons.event_available_outlined,
              title: 'No doctors yet',
              message: 'Add a doctor before setting schedule exceptions.',
            );
          }
          final doctorId = doctors.any((d) => d.id == _doctorId)
              ? _doctorId!
              : doctors.first.id;
          final exceptions = ref.watch(scheduleExceptionsProvider(doctorId));
          return ListView(
            padding: EdgeInsets.all(tokens.space16),
            children: [
              AppResponsiveFrame(
                child: Column(
                  crossAxisAlignment: CrossAxisAlignment.stretch,
                  children: [
                    DropdownButtonFormField<String>(
                      initialValue: doctorId,
                      decoration: const InputDecoration(labelText: 'Doctor'),
                      items: [
                        for (final doctor in doctors)
                          DropdownMenuItem(
                            value: doctor.id,
                            child: Text(doctor.fullName),
                          ),
                      ],
                      onChanged: _busy
                          ? null
                          : (value) => setState(() => _doctorId = value),
                    ),
                    SizedBox(height: tokens.space16),
                    if (_error != null) ...[
                      AppErrorBanner(message: _error!),
                      SizedBox(height: tokens.space16),
                    ],
                    AppButton(
                      label: 'Add schedule exception',
                      icon: Icons.event_available_outlined,
                      onPressed: _busy
                          ? null
                          : () => showAppFormSheet<void>(
                              context,
                              title: 'Add schedule exception',
                              child: _ScheduleExceptionForm(doctorId: doctorId),
                            ),
                      expand: true,
                    ),
                    SizedBox(height: tokens.space24),
                    exceptions.when(
                      loading: () => const AppLoadingIndicator(
                        label: 'Loading schedule exceptions',
                      ),
                      error: (error, _) => AppErrorState(
                        message: error is ApiException
                            ? error.message
                            : "We couldn't load schedule exceptions.",
                        onRetry: () => ref.invalidate(
                          scheduleExceptionsProvider(doctorId),
                        ),
                      ),
                      data: (exceptions) {
                        if (exceptions.isEmpty) {
                          return const AppEmptyState(
                            icon: Icons.event_available_outlined,
                            title: 'No schedule exceptions',
                            message: 'Exceptions override the normal working hours for one date.',
                          );
                        }
                        return Column(
                          crossAxisAlignment: CrossAxisAlignment.stretch,
                          children: [
                            for (final exception in exceptions)
                              Padding(
                                padding: EdgeInsets.only(
                                  bottom: tokens.space12,
                                ),
                                child: AppCard(
                                  child: Row(
                                    children: [
                                      Expanded(
                                        child: Column(
                                          crossAxisAlignment:
                                              CrossAxisAlignment.start,
                                          children: [
                                            Text(
                                              exception.date,
                                              style:
                                                  theme.textTheme.titleMedium,
                                            ),
                                            SizedBox(height: tokens.space4),
                                            Text(
                                              _summary(exception),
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
                                      TextButton(
                                        onPressed: _busy
                                            ? null
                                            : () =>
                                                  _delete(doctorId, exception),
                                        child: const Text('Delete'),
                                      ),
                                    ],
                                  ),
                                ),
                              ),
                          ],
                        );
                      },
                    ),
                  ],
                ),
              ),
            ],
          );
        },
      ),
    );
  }

  String _summary(DoctorScheduleException exception) {
    final reason = exception.reason;
    if (exception.isAvailable) {
      final start = _shortTime(exception.startTime ?? '');
      final end = _shortTime(exception.endTime ?? '');
      return 'Available $start–$end${reason == null ? '' : ' · $reason'}';
    }
    return 'Unavailable${reason == null ? '' : ' · $reason'}';
  }

  String _shortTime(String value) =>
      value.length >= 5 ? value.substring(0, 5) : value;
}

class _ScheduleExceptionForm extends ConsumerStatefulWidget {
  const _ScheduleExceptionForm({required this.doctorId});

  final String doctorId;

  @override
  ConsumerState<_ScheduleExceptionForm> createState() =>
      _ScheduleExceptionFormState();
}

class _ScheduleExceptionFormState
    extends ConsumerState<_ScheduleExceptionForm> {
  final _date = TextEditingController();
  final _startTime = TextEditingController();
  final _endTime = TextEditingController();
  final _reason = TextEditingController();
  bool _isAvailable = true;
  bool _busy = false;
  String? _error;

  @override
  void dispose() {
    _date.dispose();
    _startTime.dispose();
    _endTime.dispose();
    _reason.dispose();
    super.dispose();
  }

  bool _validDate(String value) =>
      RegExp(r'^\d{4}-\d{2}-\d{2}$').hasMatch(value) &&
      DateTime.tryParse(value) != null;

  bool _validTime(String value) =>
      RegExp(r'^([01]\d|2[0-3]):[0-5]\d$').hasMatch(value);

  Future<void> _submit() async {
    final date = _date.text.trim();
    if (!_validDate(date)) {
      setState(() => _error = 'Use a date like 2027-01-01.');
      return;
    }
    final startTime = _startTime.text.trim();
    final endTime = _endTime.text.trim();
    if (_isAvailable) {
      if (!_validTime(startTime) || !_validTime(endTime)) {
        setState(() => _error = 'Use 24-hour times like 09:00.');
        return;
      }
      if (startTime.compareTo(endTime) >= 0) {
        setState(() => _error = 'The end time must be after the start time.');
        return;
      }
    }
    setState(() {
      _busy = true;
      _error = null;
    });
    try {
      await ref
          .read(administrationRepositoryProvider)
          .createScheduleException(
            doctorId: widget.doctorId,
            date: date,
            isAvailable: _isAvailable,
            startTime: startTime,
            endTime: endTime,
            reason: _reason.text,
          );
      ref.invalidate(scheduleExceptionsProvider(widget.doctorId));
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
        SizedBox(height: tokens.space8),
        SwitchListTile(
          contentPadding: EdgeInsets.zero,
          title: const Text('Available this day'),
          subtitle: const Text(
            'Turn off to close the whole day, or on to set different hours.',
          ),
          value: _isAvailable,
          onChanged: _busy
              ? null
              : (value) => setState(() => _isAvailable = value),
        ),
        if (_isAvailable) ...[
          SizedBox(height: tokens.space8),
          AppTextField(
            label: 'Start time',
            hintText: '09:00',
            controller: _startTime,
            enabled: !_busy,
          ),
          SizedBox(height: tokens.space12),
          AppTextField(
            label: 'End time',
            hintText: '13:00',
            controller: _endTime,
            enabled: !_busy,
          ),
        ],
        SizedBox(height: tokens.space12),
        AppTextField(
          label: 'Reason (optional)',
          controller: _reason,
          enabled: !_busy,
        ),
        SizedBox(height: tokens.space24),
        AppButton(
          label: 'Add schedule exception',
          onPressed: _busy ? null : _submit,
          isLoading: _busy,
          expand: true,
        ),
        SizedBox(height: tokens.space8),
      ],
    );
  }
}
