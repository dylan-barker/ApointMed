import 'package:flutter/material.dart';

import '../../../../app/theme/app_tokens.dart';
import '../../../../core/utils/clinic_time.dart';

class AvailabilityDateSelector extends StatelessWidget {
  const AvailabilityDateSelector({
    super.key,
    required this.days,
    required this.availableCounts,
    required this.selectedDate,
    required this.onSelected,
  });

  /// Clinic-local dates to show, including unavailable ones.
  final List<DateTime> days;
  final Map<String, int> availableCounts;
  final String? selectedDate;
  final ValueChanged<String> onSelected;

  @override
  Widget build(BuildContext context) {
    final tokens = context.tokens;
    final scale = MediaQuery.textScalerOf(context).scale(16) / 16;
    final chips = [
      for (final day in days)
        Builder(
          builder: (context) {
            final key = ClinicTime.dateKey(day);
            final count = availableCounts[key] ?? 0;
            final available = count > 0;
            return _DateChip(
              day: day,
              count: count,
              available: available,
              selected: selectedDate == key,
              onTap: available ? () => onSelected(key) : null,
            );
          },
        ),
    ];
    return LayoutBuilder(
      builder: (context, constraints) {
        if (constraints.maxWidth >= 600) {
          return Wrap(
            spacing: tokens.space8,
            runSpacing: tokens.space8,
            children: chips,
          );
        }
        return SizedBox(
          height: 124 * (scale < 1 ? 1 : scale),
          child: ListView.separated(
            scrollDirection: Axis.horizontal,
            itemCount: chips.length,
            separatorBuilder: (_, _) => SizedBox(width: tokens.space8),
            itemBuilder: (context, index) => chips[index],
          ),
        );
      },
    );
  }
}

class _DateChip extends StatelessWidget {
  const _DateChip({
    required this.day,
    required this.count,
    required this.available,
    required this.selected,
    required this.onTap,
  });

  final DateTime day;
  final int count;
  final bool available;
  final bool selected;
  final VoidCallback? onTap;

  @override
  Widget build(BuildContext context) {
    final theme = Theme.of(context);
    final tokens = context.tokens;
    final scheme = theme.colorScheme;
    final scale = MediaQuery.textScalerOf(context).scale(16) / 16;
    final resolvedScale = scale < 1 ? 1.0 : scale;
    final foreground = selected
        ? scheme.onPrimary
        : available
        ? scheme.onSurface
        : scheme.onSurfaceVariant;

    return Semantics(
      button: true,
      selected: selected,
      enabled: available,
      label: available
          ? '${ClinicTime.longDate(day)}, available, $count slots'
          : '${ClinicTime.longDate(day)}, unavailable',
      excludeSemantics: true,
      child: Material(
        color: Colors.transparent,
        child: InkWell(
          onTap: onTap,
          borderRadius: BorderRadius.circular(tokens.radiusControl),
          child: Container(
            width: 76 * resolvedScale,
            padding: EdgeInsets.symmetric(
              horizontal: tokens.space8,
              vertical: tokens.space8,
            ),
            decoration: BoxDecoration(
              color: selected
                  ? scheme.primary
                  : available
                  ? scheme.surface
                  : scheme.surfaceContainerHighest,
              borderRadius: BorderRadius.circular(tokens.radiusControl),
              border: Border.all(
                color: selected ? scheme.primary : scheme.outlineVariant,
              ),
            ),
            child: Column(
              mainAxisAlignment: MainAxisAlignment.center,
              children: [
                Text(
                  _weekday(day.weekday),
                  style: theme.textTheme.labelMedium?.copyWith(
                    color: foreground,
                  ),
                ),
                SizedBox(height: tokens.space4),
                Text(
                  '${day.day}',
                  style: theme.textTheme.titleLarge?.copyWith(
                    color: foreground,
                    decoration: available ? null : TextDecoration.lineThrough,
                  ),
                ),
                SizedBox(height: tokens.space4),
                Text(
                  available ? '$count slots' : 'No slots',
                  softWrap: false,
                  textAlign: TextAlign.center,
                  style: theme.textTheme.bodySmall?.copyWith(
                    color: foreground,
                    fontSize: 11,
                  ),
                ),
              ],
            ),
          ),
        ),
      ),
    );
  }

  String _weekday(int weekday) =>
      const ['', 'Mon', 'Tue', 'Wed', 'Thu', 'Fri', 'Sat', 'Sun'][weekday];
}
