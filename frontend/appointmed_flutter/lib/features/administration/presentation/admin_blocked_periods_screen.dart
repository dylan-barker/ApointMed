import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../../../app/theme/app_tokens.dart';
import '../../../core/errors/api_exception.dart';
import '../../../core/utils/clinic_time.dart';
import '../../../core/widgets/app_button.dart';
import '../../../core/widgets/app_card.dart';
import '../../../core/widgets/app_form_sheet.dart';
import '../../../core/widgets/app_responsive_frame.dart';
import '../../../core/widgets/app_state_widgets.dart';
import '../../../core/widgets/app_text_field.dart';
import '../../clinic/data/clinic_providers.dart';
import '../../doctors/data/doctor_providers.dart';
import '../data/administration_providers.dart';
import '../domain/administration_models.dart';

class AdminBlockedPeriodsScreen extends ConsumerStatefulWidget {
  const AdminBlockedPeriodsScreen({super.key});

  @override
  ConsumerState<AdminBlockedPeriodsScreen> createState() =>
      _AdminBlockedPeriodsScreenState();
}

class _AdminBlockedPeriodsScreenState
    extends ConsumerState<AdminBlockedPeriodsScreen> {
  String? _doctorId;
  bool _busy = false;
  String? _error;

  Future<void> _deactivate(String doctorId, DoctorBlockedPeriod period) async {
    setState(() {
      _busy = true;
      _error = null;
    });
    try {
      await ref
          .read(administrationRepositoryProvider)
          .deactivateBlockedPeriod(doctorId: doctorId, id: period.id);
      ref.invalidate(blockedPeriodsProvider(doctorId));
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
    final timeZoneId =
        ref.watch(clinicTimeZoneProvider).value ?? 'Africa/Johannesburg';
    return Scaffold(
      appBar: AppBar(title: const Text('Blocked periods')),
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
              icon: Icons.block_outlined,
              title: 'No doctors yet',
              message: 'Add a doctor before blocking time off.',
            );
          }
          final doctorId = doctors.any((d) => d.id == _doctorId)
              ? _doctorId!
              : doctors.first.id;
          final periods = ref.watch(blockedPeriodsProvider(doctorId));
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
                      label: 'Add blocked period',
                      icon: Icons.block_outlined,
                      onPressed: _busy
                          ? null
                          : () => showAppFormSheet<void>(
                              context,
                              title: 'Add blocked period',
                              child: _BlockedPeriodForm(
                                doctorId: doctorId,
                                timeZoneId: timeZoneId,
                              ),
                            ),
                      expand: true,
                    ),
                    SizedBox(height: tokens.space24),
                    periods.when(
                      loading: () => const AppLoadingIndicator(
                        label: 'Loading blocked periods',
                      ),
                      error: (error, _) => AppErrorState(
                        message: error is ApiException
                            ? error.message
                            : "We couldn't load blocked periods.",
                        onRetry: () =>
                            ref.invalidate(blockedPeriodsProvider(doctorId)),
                      ),
                      data: (periods) {
                        if (periods.isEmpty) {
                          return const AppEmptyState(
                            icon: Icons.block_outlined,
                            title: 'No blocked periods',
                            message: 'Blocked time is unavailable for booking.',
                          );
                        }
                        return Column(
                          crossAxisAlignment: CrossAxisAlignment.stretch,
                          children: [
                            for (final period in periods)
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
                                              period.reason,
                                              style:
                                                  theme.textTheme.titleMedium,
                                            ),
                                            SizedBox(height: tokens.space4),
                                            Text(
                                              '${ClinicTime.dateTime(ClinicTime.fromUtc(period.startDateTimeUtc, timeZoneId))}'
                                              ' – '
                                              '${ClinicTime.dateTime(ClinicTime.fromUtc(period.endDateTimeUtc, timeZoneId))}',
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
                                      TextButton(
                                        onPressed: _busy
                                            ? null
                                            : () =>
                                                  _deactivate(doctorId, period),
                                        child: const Text('Deactivate'),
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
}

class _BlockedPeriodForm extends ConsumerStatefulWidget {
  const _BlockedPeriodForm({required this.doctorId, required this.timeZoneId});

  final String doctorId;
  final String timeZoneId;

  @override
  ConsumerState<_BlockedPeriodForm> createState() => _BlockedPeriodFormState();
}

class _BlockedPeriodFormState extends ConsumerState<_BlockedPeriodForm> {
  final _startDate = TextEditingController();
  final _startTime = TextEditingController();
  final _endDate = TextEditingController();
  final _endTime = TextEditingController();
  final _reason = TextEditingController();
  bool _busy = false;
  String? _error;

  @override
  void dispose() {
    _startDate.dispose();
    _startTime.dispose();
    _endDate.dispose();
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
    final startDate = _startDate.text.trim();
    final startTime = _startTime.text.trim();
    final endDate = _endDate.text.trim();
    final endTime = _endTime.text.trim();
    if (!_validDate(startDate) ||
        !_validDate(endDate) ||
        !_validTime(startTime) ||
        !_validTime(endTime)) {
      setState(
        () =>
            _error = 'Use dates like 2027-01-01 and 24-hour times like 09:00.',
      );
      return;
    }
    if (_reason.text.trim().isEmpty) {
      setState(() => _error = 'Enter a reason.');
      return;
    }
    final start = ClinicTime.toUtc(startDate, startTime, widget.timeZoneId);
    final end = ClinicTime.toUtc(endDate, endTime, widget.timeZoneId);
    if (!end.isAfter(start)) {
      setState(() => _error = 'The end must be after the start.');
      return;
    }
    setState(() {
      _busy = true;
      _error = null;
    });
    try {
      await ref
          .read(administrationRepositoryProvider)
          .createBlockedPeriod(
            doctorId: widget.doctorId,
            startDateTimeUtc: start,
            endDateTimeUtc: end,
            reason: _reason.text,
          );
      ref.invalidate(blockedPeriodsProvider(widget.doctorId));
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
          label: 'Start date',
          hintText: '2027-01-01',
          controller: _startDate,
          enabled: !_busy,
        ),
        SizedBox(height: tokens.space12),
        AppTextField(
          label: 'Start time',
          hintText: '09:00',
          controller: _startTime,
          enabled: !_busy,
        ),
        SizedBox(height: tokens.space12),
        AppTextField(
          label: 'End date',
          hintText: '2027-01-01',
          controller: _endDate,
          enabled: !_busy,
        ),
        SizedBox(height: tokens.space12),
        AppTextField(
          label: 'End time',
          hintText: '12:00',
          controller: _endTime,
          enabled: !_busy,
        ),
        SizedBox(height: tokens.space12),
        AppTextField(label: 'Reason', controller: _reason, enabled: !_busy),
        SizedBox(height: tokens.space24),
        AppButton(
          label: 'Add blocked period',
          onPressed: _busy ? null : _submit,
          isLoading: _busy,
          expand: true,
        ),
        SizedBox(height: tokens.space8),
      ],
    );
  }
}
