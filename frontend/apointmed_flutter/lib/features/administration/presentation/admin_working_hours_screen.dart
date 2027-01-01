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
import '../../availability/data/availability_providers.dart';
import '../../availability/domain/availability_models.dart';
import '../../doctors/data/doctor_providers.dart';

class AdminWorkingHoursScreen extends ConsumerStatefulWidget {
  const AdminWorkingHoursScreen({super.key});

  @override
  ConsumerState<AdminWorkingHoursScreen> createState() =>
      _AdminWorkingHoursScreenState();
}

class _AdminWorkingHoursScreenState
    extends ConsumerState<AdminWorkingHoursScreen> {
  String? _doctorId;
  bool _busy = false;
  String? _error;

  Future<void> _deactivate(String doctorId, WorkingHour hour) async {
    setState(() {
      _busy = true;
      _error = null;
    });
    try {
      await ref
          .read(availabilityRepositoryProvider)
          .deactivateWorkingHour(doctorId: doctorId, id: hour.id);
      ref.invalidate(workingHoursProvider(doctorId));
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
      appBar: AppBar(title: const Text('Working hours')),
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
              icon: Icons.schedule_outlined,
              title: 'No doctors yet',
              message: 'Add a doctor before setting working hours.',
            );
          }
          final doctorId = doctors.any((d) => d.id == _doctorId)
              ? _doctorId!
              : doctors.first.id;
          final hours = ref.watch(workingHoursProvider(doctorId));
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
                      label: 'Add working hours',
                      icon: Icons.add,
                      onPressed: _busy
                          ? null
                          : () => showAppFormSheet<void>(
                              context,
                              title: 'Add working hours',
                              child: _AddWorkingHourForm(doctorId: doctorId),
                            ),
                      expand: true,
                    ),
                    SizedBox(height: tokens.space24),
                    hours.when(
                      loading: () => const AppLoadingIndicator(
                        label: 'Loading working hours',
                      ),
                      error: (error, _) => AppErrorState(
                        message: error is ApiException
                            ? error.message
                            : "We couldn't load working hours.",
                        onRetry: () =>
                            ref.invalidate(workingHoursProvider(doctorId)),
                      ),
                      data: (hours) {
                        final sorted = [...hours]
                          ..sort(
                            (a, b) =>
                                _dayOrder(a.dayOfWeek)
                                    .compareTo(_dayOrder(b.dayOfWeek)),
                          );
                        if (sorted.isEmpty) {
                          return const AppEmptyState(
                            icon: Icons.schedule_outlined,
                            title: 'No working hours yet',
                            message:
                                'Add the days and times this doctor works.',
                          );
                        }
                        return Column(
                          crossAxisAlignment: CrossAxisAlignment.stretch,
                          children: [
                            for (final hour in sorted)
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
                                              hour.dayOfWeek,
                                              style:
                                                  theme.textTheme.titleMedium,
                                            ),
                                            SizedBox(height: tokens.space4),
                                            Text(
                                              '${_shortTime(hour.startTime)} – '
                                              '${_shortTime(hour.endTime)}'
                                              '${hour.isActive ? '' : ' · Inactive'}',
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
                                      if (hour.isActive)
                                        TextButton(
                                          onPressed: _busy
                                              ? null
                                              : () =>
                                                    _deactivate(doctorId, hour),
                                          child: const Text('Remove'),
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

  String _shortTime(String value) =>
      value.length >= 5 ? value.substring(0, 5) : value;

  int _dayOrder(String day) => switch (day.toLowerCase()) {
    'monday' => 1,
    'tuesday' => 2,
    'wednesday' => 3,
    'thursday' => 4,
    'friday' => 5,
    'saturday' => 6,
    _ => 7,
  };
}

class _AddWorkingHourForm extends ConsumerStatefulWidget {
  const _AddWorkingHourForm({required this.doctorId});

  final String doctorId;

  @override
  ConsumerState<_AddWorkingHourForm> createState() =>
      _AddWorkingHourFormState();
}

class _AddWorkingHourFormState extends ConsumerState<_AddWorkingHourForm> {
  final _start = TextEditingController();
  final _end = TextEditingController();
  String _day = 'Monday';
  bool _busy = false;
  String? _error;

  @override
  void dispose() {
    _start.dispose();
    _end.dispose();
    super.dispose();
  }

  Future<void> _submit() async {
    final start = _start.text.trim();
    final end = _end.text.trim();
    if (!_looksLikeTime(start) || !_looksLikeTime(end)) {
      setState(() => _error = 'Use 24-hour time like 09:00.');
      return;
    }
    if (start.compareTo(end) >= 0) {
      setState(() => _error = 'The end time must be after the start time.');
      return;
    }
    setState(() {
      _busy = true;
      _error = null;
    });
    try {
      await ref
          .read(availabilityRepositoryProvider)
          .createWorkingHour(
            doctorId: widget.doctorId,
            dayOfWeek: _day,
            startTime: start,
            endTime: end,
          );
      ref.invalidate(workingHoursProvider(widget.doctorId));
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

  bool _looksLikeTime(String value) =>
      RegExp(r'^([01]\d|2[0-3]):[0-5]\d$').hasMatch(value);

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
        DropdownButtonFormField<String>(
          initialValue: _day,
          decoration: const InputDecoration(labelText: 'Day'),
          items: [
            for (final day in const [
              'Monday',
              'Tuesday',
              'Wednesday',
              'Thursday',
              'Friday',
              'Saturday',
              'Sunday',
            ])
              DropdownMenuItem(value: day, child: Text(day)),
          ],
          onChanged: _busy ? null : (value) => setState(() => _day = value!),
        ),
        SizedBox(height: tokens.space12),
        AppTextField(
          label: 'Start time',
          hintText: '09:00',
          controller: _start,
          enabled: !_busy,
          keyboardType: TextInputType.datetime,
        ),
        SizedBox(height: tokens.space12),
        AppTextField(
          label: 'End time',
          hintText: '17:00',
          controller: _end,
          enabled: !_busy,
          keyboardType: TextInputType.datetime,
        ),
        SizedBox(height: tokens.space24),
        AppButton(
          label: 'Add hours',
          onPressed: _busy ? null : _submit,
          isLoading: _busy,
          expand: true,
        ),
        SizedBox(height: tokens.space8),
      ],
    );
  }
}
