import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../../../app/theme/app_tokens.dart';
import '../../../core/errors/api_exception.dart';
import '../../../core/widgets/app_button.dart';
import '../../../core/widgets/app_responsive_frame.dart';
import '../../../core/widgets/app_state_widgets.dart';
import '../../../core/widgets/app_text_field.dart';
import '../../clinic/data/clinic_providers.dart';
import '../data/administration_providers.dart';
import '../domain/administration_models.dart';

class AdminBookingPolicyScreen extends ConsumerWidget {
  const AdminBookingPolicyScreen({super.key});

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final tokens = context.tokens;
    final policy = ref.watch(bookingPolicyProvider);
    return Scaffold(
      appBar: AppBar(title: const Text('Booking policy')),
      body: policy.when(
        loading: () =>
            const AppLoadingIndicator(label: 'Loading booking policy'),
        error: (error, _) => AppErrorState(
          message: error is ApiException
              ? error.message
              : "We couldn't load the booking policy. Try again.",
          onRetry: () => ref.invalidate(bookingPolicyProvider),
        ),
        data: (policy) => ListView(
          padding: EdgeInsets.all(tokens.space16),
          children: [
            AppResponsiveFrame(child: _BookingPolicyForm(policy: policy)),
          ],
        ),
      ),
    );
  }
}

class _BookingPolicyForm extends ConsumerStatefulWidget {
  const _BookingPolicyForm({required this.policy});

  final BookingPolicy policy;

  @override
  ConsumerState<_BookingPolicyForm> createState() => _BookingPolicyFormState();
}

class _BookingPolicyFormState extends ConsumerState<_BookingPolicyForm> {
  late final TextEditingController _timeZone;
  late final TextEditingController _pendingHoldHours;
  late final TextEditingController _pendingExpiryMinutes;
  late final TextEditingController _cancellationCutoffHours;
  late final TextEditingController _minimumNoticeMinutes;
  late final TextEditingController _bookingWindowDays;
  late final TextEditingController _slotIntervalMinutes;
  bool _busy = false;
  String? _error;

  @override
  void initState() {
    super.initState();
    final policy = widget.policy;
    _timeZone = TextEditingController(text: policy.clinicTimeZoneId);
    _pendingHoldHours = TextEditingController(
      text: '${policy.pendingHoldHours}',
    );
    _pendingExpiryMinutes = TextEditingController(
      text: '${policy.pendingExpiryBeforeAppointmentMinutes}',
    );
    _cancellationCutoffHours = TextEditingController(
      text: '${policy.patientCancellationCutoffHours}',
    );
    _minimumNoticeMinutes = TextEditingController(
      text: '${policy.minimumBookingNoticeMinutes}',
    );
    _bookingWindowDays = TextEditingController(
      text: '${policy.bookingWindowDays}',
    );
    _slotIntervalMinutes = TextEditingController(
      text: '${policy.slotIntervalMinutes}',
    );
  }

  @override
  void dispose() {
    _timeZone.dispose();
    _pendingHoldHours.dispose();
    _pendingExpiryMinutes.dispose();
    _cancellationCutoffHours.dispose();
    _minimumNoticeMinutes.dispose();
    _bookingWindowDays.dispose();
    _slotIntervalMinutes.dispose();
    super.dispose();
  }

  int? _parse(TextEditingController controller) =>
      int.tryParse(controller.text.trim());

  Future<void> _submit() async {
    if (_timeZone.text.trim().isEmpty) {
      setState(() => _error = 'Enter the clinic time zone.');
      return;
    }
    final pendingHoldHours = _parse(_pendingHoldHours);
    final pendingExpiryMinutes = _parse(_pendingExpiryMinutes);
    final cancellationCutoffHours = _parse(_cancellationCutoffHours);
    final minimumNoticeMinutes = _parse(_minimumNoticeMinutes);
    final bookingWindowDays = _parse(_bookingWindowDays);
    final slotIntervalMinutes = _parse(_slotIntervalMinutes);
    if (pendingHoldHours == null ||
        pendingExpiryMinutes == null ||
        cancellationCutoffHours == null ||
        minimumNoticeMinutes == null ||
        bookingWindowDays == null ||
        slotIntervalMinutes == null ||
        pendingHoldHours <= 0 ||
        pendingExpiryMinutes <= 0 ||
        cancellationCutoffHours <= 0 ||
        minimumNoticeMinutes <= 0 ||
        bookingWindowDays <= 0 ||
        slotIntervalMinutes <= 0) {
      setState(
        () => _error = 'Policy values must be whole numbers above zero.',
      );
      return;
    }
    setState(() {
      _busy = true;
      _error = null;
    });
    try {
      await ref
          .read(administrationRepositoryProvider)
          .updateBookingPolicy(
            BookingPolicy(
              clinicTimeZoneId: _timeZone.text.trim(),
              pendingHoldHours: pendingHoldHours,
              pendingExpiryBeforeAppointmentMinutes: pendingExpiryMinutes,
              patientCancellationCutoffHours: cancellationCutoffHours,
              minimumBookingNoticeMinutes: minimumNoticeMinutes,
              bookingWindowDays: bookingWindowDays,
              slotIntervalMinutes: slotIntervalMinutes,
            ),
          );
      ref.invalidate(bookingPolicyProvider);
      ref.invalidate(clinicTimeZoneProvider);
      if (mounted) {
        ScaffoldMessenger.of(
          context,
        ).showSnackBar(const SnackBar(content: Text('Booking policy saved.')));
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
          label: 'Clinic time zone',
          helperText: 'IANA name, for example Africa/Johannesburg.',
          controller: _timeZone,
          enabled: !_busy,
        ),
        SizedBox(height: tokens.space12),
        AppTextField(
          label: 'Pending hold (hours)',
          controller: _pendingHoldHours,
          enabled: !_busy,
          keyboardType: TextInputType.number,
        ),
        SizedBox(height: tokens.space12),
        AppTextField(
          label: 'Pending expiry before appointment (minutes)',
          controller: _pendingExpiryMinutes,
          enabled: !_busy,
          keyboardType: TextInputType.number,
        ),
        SizedBox(height: tokens.space12),
        AppTextField(
          label: 'Patient cancellation cutoff (hours)',
          controller: _cancellationCutoffHours,
          enabled: !_busy,
          keyboardType: TextInputType.number,
        ),
        SizedBox(height: tokens.space12),
        AppTextField(
          label: 'Minimum booking notice (minutes)',
          controller: _minimumNoticeMinutes,
          enabled: !_busy,
          keyboardType: TextInputType.number,
        ),
        SizedBox(height: tokens.space12),
        AppTextField(
          label: 'Booking window (days)',
          controller: _bookingWindowDays,
          enabled: !_busy,
          keyboardType: TextInputType.number,
        ),
        SizedBox(height: tokens.space12),
        AppTextField(
          label: 'Slot interval (minutes)',
          controller: _slotIntervalMinutes,
          enabled: !_busy,
          keyboardType: TextInputType.number,
        ),
        SizedBox(height: tokens.space24),
        AppButton(
          label: 'Save booking policy',
          onPressed: _busy ? null : _submit,
          isLoading: _busy,
          expand: true,
        ),
        SizedBox(height: tokens.space8),
      ],
    );
  }
}
