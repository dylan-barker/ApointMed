import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../../../app/theme/app_tokens.dart';
import '../../../core/errors/api_exception.dart';
import '../../../core/utils/clinic_time.dart';
import '../../../core/widgets/app_button.dart';
import '../../../core/widgets/app_card.dart';
import '../../../core/widgets/app_responsive_frame.dart';
import '../../../core/widgets/app_state_widgets.dart';
import '../../../core/widgets/app_text_field.dart';
import '../data/administration_providers.dart';
import '../domain/administration_models.dart';

class AdminReportsScreen extends ConsumerStatefulWidget {
  const AdminReportsScreen({super.key});

  @override
  ConsumerState<AdminReportsScreen> createState() => _AdminReportsScreenState();
}

class _AdminReportsScreenState extends ConsumerState<AdminReportsScreen> {
  late final TextEditingController _fromController;
  late final TextEditingController _toController;
  late AdminReportRange _range;
  String? _validationError;

  @override
  void initState() {
    super.initState();
    final now = DateTime.now();
    final monthStart = DateTime(now.year, now.month);
    _fromController = TextEditingController(
      text: ClinicTime.dateKey(monthStart),
    );
    _toController = TextEditingController(text: ClinicTime.dateKey(now));
    _range = (from: _fromController.text, to: _toController.text);
  }

  @override
  void dispose() {
    _fromController.dispose();
    _toController.dispose();
    super.dispose();
  }

  void _runReport() {
    final from = _fromController.text.trim();
    final to = _toController.text.trim();
    if (!_isDate(from) || !_isDate(to)) {
      setState(() => _validationError = 'Use dates like 2027-01-01.');
      return;
    }
    if (to.compareTo(from) < 0) {
      setState(
        () => _validationError =
            'The end date must be on or after the start date.',
      );
      return;
    }

    final range = (from: from, to: to);
    if (range == _range) {
      ref.invalidate(adminReportProvider(range));
    }
    setState(() {
      _range = range;
      _validationError = null;
    });
  }

  bool _isDate(String value) =>
      RegExp(r'^\d{4}-\d{2}-\d{2}$').hasMatch(value) &&
      DateTime.tryParse(value) != null;

  @override
  Widget build(BuildContext context) {
    final tokens = context.tokens;
    final report = ref.watch(adminReportProvider(_range));
    return Scaffold(
      appBar: AppBar(title: const Text('Reports')),
      body: ListView(
        padding: EdgeInsets.all(tokens.space16),
        children: [
          AppResponsiveFrame(
            child: Column(
              crossAxisAlignment: CrossAxisAlignment.stretch,
              children: [
                AppTextField(
                  label: 'From',
                  hintText: '2027-01-01',
                  controller: _fromController,
                ),
                SizedBox(height: tokens.space12),
                AppTextField(
                  label: 'To',
                  hintText: '2027-01-31',
                  controller: _toController,
                ),
                if (_validationError != null) ...[
                  SizedBox(height: tokens.space12),
                  AppErrorBanner(message: _validationError!),
                ],
                SizedBox(height: tokens.space16),
                AppButton(
                  label: 'Run report',
                  icon: Icons.refresh,
                  onPressed: _runReport,
                  expand: true,
                ),
                SizedBox(height: tokens.space24),
                report.when(
                  loading: () => const SizedBox(
                    height: 240,
                    child: AppLoadingIndicator(label: 'Loading report'),
                  ),
                  error: (error, _) => AppErrorState(
                    message: error is ApiException
                        ? error.message
                        : "We couldn't load the report. Try again.",
                    onRetry: () => ref.invalidate(adminReportProvider(_range)),
                  ),
                  data: (data) => _ReportContent(report: data),
                ),
              ],
            ),
          ),
        ],
      ),
    );
  }
}

class _ReportContent extends StatelessWidget {
  const _ReportContent({required this.report});

  final AdminReport report;

  @override
  Widget build(BuildContext context) {
    final tokens = context.tokens;
    return Column(
      crossAxisAlignment: CrossAxisAlignment.stretch,
      children: [
        Text(
          '${report.from} to ${report.to} · ${report.timeZoneId}',
          style: Theme.of(context).textTheme.bodySmall
              ?.copyWith(color: Theme.of(context).colorScheme.onSurfaceVariant),
        ),
        SizedBox(height: tokens.space16),
        Wrap(
          spacing: tokens.space16,
          runSpacing: tokens.space16,
          children: [
            _MetricCard(label: 'Bookings', value: '${report.totalBookings}'),
            _MetricCard(
              label: 'Cancellation rate',
              value: _formatRate(report.cancellationRate),
            ),
            _MetricCard(
              label: 'No-show rate',
              value: _formatRate(report.noShowRate),
            ),
            _MetricCard(
              label: 'Utilisation',
              value: _formatRate(report.utilisationRate),
            ),
          ],
        ),
        SizedBox(height: tokens.space24),
        _ReportSection(
          title: 'Bookings by status',
          rows: [
            for (final row in report.bookingsByStatus)
              _ReportRow(
                label: _statusLabel(row.status),
                value: '${row.count}',
              ),
          ],
        ),
        SizedBox(height: tokens.space24),
        _ReportSection(
          title: 'Bookings by doctor',
          emptyMessage: 'No doctors found.',
          rows: [
            for (final row in report.bookingsByDoctor)
              _ReportRow(
                label: row.doctorName,
                subtitle: '${row.totalBookings} bookings',
                value: '${_formatRate(row.utilisationRate)} utilisation',
              ),
          ],
        ),
        SizedBox(height: tokens.space24),
        _ReportSection(
          title: 'Bookings by service',
          emptyMessage: 'No bookings in this date range.',
          rows: [
            for (final row in report.bookingsByService)
              _ReportRow(
                label: row.serviceName,
                value: '${row.totalBookings} bookings',
              ),
          ],
        ),
      ],
    );
  }
}

class _MetricCard extends StatelessWidget {
  const _MetricCard({required this.label, required this.value});

  final String label;
  final String value;

  @override
  Widget build(BuildContext context) {
    final theme = Theme.of(context);
    final tokens = context.tokens;
    final width = MediaQuery.sizeOf(context).width >= 600
        ? 200.0
        : double.infinity;
    return SizedBox(
      width: width,
      child: AppCard(
        child: Column(
          crossAxisAlignment: CrossAxisAlignment.start,
          children: [
            Text(
              label,
              style: theme.textTheme.labelLarge?.copyWith(
                color: theme.colorScheme.onSurfaceVariant,
              ),
            ),
            SizedBox(height: tokens.space4),
            Text(value, style: theme.textTheme.headlineSmall),
          ],
        ),
      ),
    );
  }
}

class _ReportSection extends StatelessWidget {
  const _ReportSection({
    required this.title,
    required this.rows,
    this.emptyMessage = 'No data for this date range.',
  });

  final String title;
  final List<Widget> rows;
  final String emptyMessage;

  @override
  Widget build(BuildContext context) {
    final theme = Theme.of(context);
    final tokens = context.tokens;
    return Column(
      crossAxisAlignment: CrossAxisAlignment.stretch,
      children: [
        Text(title, style: theme.textTheme.titleMedium),
        SizedBox(height: tokens.space8),
        AppCard(
          child: rows.isEmpty
              ? Text(
                  emptyMessage,
                  style: theme.textTheme.bodyMedium?.copyWith(
                    color: theme.colorScheme.onSurfaceVariant,
                  ),
                )
              : Column(
                  children: [
                    for (var index = 0; index < rows.length; index++) ...[
                      if (index > 0) Divider(height: tokens.space24),
                      rows[index],
                    ],
                  ],
                ),
        ),
      ],
    );
  }
}

class _ReportRow extends StatelessWidget {
  const _ReportRow({required this.label, required this.value, this.subtitle});

  final String label;
  final String value;
  final String? subtitle;

  @override
  Widget build(BuildContext context) {
    final theme = Theme.of(context);
    final tokens = context.tokens;
    return Row(
      crossAxisAlignment: CrossAxisAlignment.start,
      children: [
        Expanded(
          child: Column(
            crossAxisAlignment: CrossAxisAlignment.start,
            children: [
              Text(label, style: theme.textTheme.bodyLarge),
              if (subtitle != null) ...[
                SizedBox(height: tokens.space4),
                Text(
                  subtitle!,
                  style: theme.textTheme.bodySmall?.copyWith(
                    color: theme.colorScheme.onSurfaceVariant,
                  ),
                ),
              ],
            ],
          ),
        ),
        SizedBox(width: tokens.space12),
        Text(value, style: theme.textTheme.bodyMedium),
      ],
    );
  }
}

String _formatRate(double? rate) {
  return rate == null ? '—' : '${(rate * 100).toStringAsFixed(1)}%';
}

String _statusLabel(String status) {
  return switch (status) {
    'Pending' => 'Awaiting confirmation',
    'NoShow' => 'Missed',
    _ => status,
  };
}
