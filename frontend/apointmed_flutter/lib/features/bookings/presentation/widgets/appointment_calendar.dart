import 'package:flutter/material.dart';

import '../../../../app/theme/app_theme.dart';
import '../../../../app/theme/app_tokens.dart';
import '../../../../core/utils/clinic_time.dart';
import '../../../../core/widgets/app_card.dart';

/// Month grid that marks days with appointments and lets the patient pick one.
class AppointmentCalendar extends StatefulWidget {
  const AppointmentCalendar({
    super.key,
    required this.timeZoneId,
    required this.initialDate,
    required this.selectedDate,
    required this.appointmentCounts,
    required this.onSelected,
  });

  final String timeZoneId;

  /// Clinic-local `YYYY-MM-DD` date that decides the first visible month.
  final String initialDate;
  final String? selectedDate;
  final Map<String, int> appointmentCounts;
  final ValueChanged<String> onSelected;

  @override
  State<AppointmentCalendar> createState() => _AppointmentCalendarState();
}

class _AppointmentCalendarState extends State<AppointmentCalendar> {
  late DateTime _visibleMonth;
  late final DateTime _today;

  @override
  void initState() {
    super.initState();
    final initial = DateTime.parse(widget.initialDate);
    _visibleMonth = DateTime(initial.year, initial.month);
    final now = ClinicTime.now(widget.timeZoneId);
    _today = DateTime(now.year, now.month, now.day);
  }

  void _moveMonth(int delta) {
    setState(() {
      _visibleMonth = DateTime(_visibleMonth.year, _visibleMonth.month + delta);
    });
  }

  @override
  Widget build(BuildContext context) {
    final theme = Theme.of(context);
    final tokens = context.tokens;
    final year = _visibleMonth.year;
    final month = _visibleMonth.month;
    final daysInMonth = DateTime(year, month + 1, 0).day;
    final leadingBlanks = DateTime(year, month, 1).weekday - 1;
    final totalCells = ((leadingBlanks + daysInMonth + 6) ~/ 7) * 7;
    final monthLabel = MaterialLocalizations.of(context)
        .formatMonthYear(_visibleMonth);

    return AppCard(
      padding: EdgeInsets.all(tokens.space16),
      child: Column(
        crossAxisAlignment: CrossAxisAlignment.stretch,
        children: [
          Row(
            children: [
              Expanded(
                child: Text(monthLabel, style: theme.textTheme.titleLarge),
              ),
              IconButton(
                onPressed: () => _moveMonth(-1),
                tooltip: 'Previous month',
                icon: const Icon(Icons.chevron_left),
              ),
              IconButton(
                onPressed: () => _moveMonth(1),
                tooltip: 'Next month',
                icon: const Icon(Icons.chevron_right),
              ),
            ],
          ),
          SizedBox(height: tokens.space8),
          ExcludeSemantics(
            child: Row(
              children: [
                for (final weekday in const [
                  'Mon',
                  'Tue',
                  'Wed',
                  'Thu',
                  'Fri',
                  'Sat',
                  'Sun',
                ])
                  Expanded(
                    child: Center(
                      child: Text(
                        weekday,
                        style: theme.textTheme.labelSmall?.copyWith(
                          color: theme.colorScheme.onSurfaceVariant,
                          letterSpacing: 0.8,
                        ),
                      ),
                    ),
                  ),
              ],
            ),
          ),
          SizedBox(height: tokens.space8),
          GridView.builder(
            shrinkWrap: true,
            physics: const NeverScrollableScrollPhysics(),
            padding: EdgeInsets.zero,
            itemCount: totalCells,
            gridDelegate: SliverGridDelegateWithFixedCrossAxisCount(
              crossAxisCount: 7,
              mainAxisSpacing: tokens.space4,
              crossAxisSpacing: tokens.space4,
              childAspectRatio: 1,
            ),
            itemBuilder: (context, index) {
              final dayNumber = index - leadingBlanks + 1;
              if (dayNumber < 1 || dayNumber > daysInMonth) {
                return const SizedBox.shrink();
              }
              final date = DateTime(year, month, dayNumber);
              final dateKey = ClinicTime.dateKey(date);
              return _CalendarDay(
                date: date,
                count: widget.appointmentCounts[dateKey] ?? 0,
                selected: widget.selectedDate == dateKey,
                isToday: _sameDate(date, _today),
                onTap: () => widget.onSelected(dateKey),
              );
            },
          ),
        ],
      ),
    );
  }

  static bool _sameDate(DateTime a, DateTime b) {
    return a.year == b.year && a.month == b.month && a.day == b.day;
  }
}

class _CalendarDay extends StatefulWidget {
  const _CalendarDay({
    required this.date,
    required this.count,
    required this.selected,
    required this.isToday,
    required this.onTap,
  });

  final DateTime date;
  final int count;
  final bool selected;
  final bool isToday;
  final VoidCallback onTap;

  @override
  State<_CalendarDay> createState() => _CalendarDayState();
}

class _CalendarDayState extends State<_CalendarDay> {
  bool _focused = false;

  @override
  Widget build(BuildContext context) {
    final theme = Theme.of(context);
    final tokens = context.tokens;
    final scheme = theme.colorScheme;
    final foreground = widget.selected ? scheme.onPrimary : scheme.onSurface;
    final countLabel = widget.count == 0
        ? 'no appointments'
        : '${widget.count} ${widget.count == 1 ? 'appointment' : 'appointments'}';
    final label =
        '${ClinicTime.longDate(widget.date)}, $countLabel'
        '${widget.isToday ? ', today' : ''}';

    return Semantics(
      button: true,
      selected: widget.selected,
      label: label,
      excludeSemantics: true,
      child: Material(
        color: Colors.transparent,
        child: Ink(
          decoration: BoxDecoration(
            color: widget.selected ? scheme.primary : Colors.transparent,
            borderRadius: BorderRadius.circular(tokens.radiusControl),
            border: _focused
                ? Border.all(color: AppTheme.clay, width: 2)
                : widget.isToday
                ? Border.all(color: AppTheme.clay, width: 1.5)
                : null,
          ),
          child: InkWell(
            borderRadius: BorderRadius.circular(tokens.radiusControl),
            onTap: widget.onTap,
            onFocusChange: (focused) {
              if (mounted) {
                setState(() => _focused = focused);
              }
            },
            focusColor: Colors.transparent,
            child: Center(
              child: Column(
                mainAxisSize: MainAxisSize.min,
                children: [
                  Text(
                    '${widget.date.day}',
                    style: theme.textTheme.bodyMedium?.copyWith(
                      color: foreground,
                      fontFeatures: const [FontFeature.tabularFigures()],
                    ),
                  ),
                  if (widget.count > 0) ...[
                    const SizedBox(height: 3),
                    Container(
                      width: 4,
                      height: 4,
                      decoration: BoxDecoration(
                        color: widget.selected
                            ? scheme.onPrimary
                            : AppTheme.clay,
                        shape: BoxShape.circle,
                      ),
                    ),
                  ],
                ],
              ),
            ),
          ),
        ),
      ),
    );
  }
}
