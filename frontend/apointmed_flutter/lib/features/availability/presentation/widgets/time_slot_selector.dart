import 'package:flutter/material.dart';

import '../../../../app/theme/app_tokens.dart';
import '../../domain/availability_models.dart';

class TimeSlotSelector extends StatelessWidget {
  const TimeSlotSelector({
    super.key,
    required this.slots,
    required this.selectedStartUtc,
    required this.onSelected,
    required this.dateLabel,
  });

  final List<AvailableSlot> slots;
  final DateTime? selectedStartUtc;
  final ValueChanged<AvailableSlot> onSelected;
  final String dateLabel;

  @override
  Widget build(BuildContext context) {
    final theme = Theme.of(context);
    final tokens = context.tokens;
    if (slots.isEmpty) {
      return Text(
        'No slots are available on this date.',
        style: theme.textTheme.bodyMedium?.copyWith(
          color: theme.colorScheme.onSurfaceVariant,
        ),
      );
    }

    final groups = <String, List<AvailableSlot>>{
      'Morning': [],
      'Afternoon': [],
      'Evening': [],
    };
    for (final slot in slots) {
      final hour = int.tryParse(slot.localStartTime.split(':').first) ?? 0;
      final group = hour < 12
          ? 'Morning'
          : hour < 17
          ? 'Afternoon'
          : 'Evening';
      groups[group]!.add(slot);
    }

    return Column(
      crossAxisAlignment: CrossAxisAlignment.stretch,
      children: [
        for (final entry in groups.entries)
          if (entry.value.isNotEmpty) ...[
            Text(entry.key, style: theme.textTheme.titleMedium),
            SizedBox(height: tokens.space8),
            Wrap(
              spacing: tokens.space8,
              runSpacing: tokens.space8,
              children: [
                for (final slot in entry.value)
                  _SlotChip(
                    slot: slot,
                    dateLabel: dateLabel,
                    selected: selectedStartUtc == slot.startDateTimeUtc,
                    onTap: () => onSelected(slot),
                  ),
              ],
            ),
            SizedBox(height: tokens.space24),
          ],
      ],
    );
  }
}

class _SlotChip extends StatelessWidget {
  const _SlotChip({
    required this.slot,
    required this.dateLabel,
    required this.selected,
    required this.onTap,
  });

  final AvailableSlot slot;
  final String dateLabel;
  final bool selected;
  final VoidCallback onTap;

  @override
  Widget build(BuildContext context) {
    final tokens = context.tokens;
    return Semantics(
      button: true,
      selected: selected,
      label: '${slot.startLabel}, $dateLabel, available',
      excludeSemantics: true,
      child: OutlinedButton(
        onPressed: onTap,
        style: OutlinedButton.styleFrom(
          minimumSize: Size(tokens.minTouchTarget, tokens.minTouchTarget),
          padding: EdgeInsets.symmetric(horizontal: tokens.space16),
          backgroundColor: selected
              ? Theme.of(context).colorScheme.primary
              : null,
          foregroundColor: selected
              ? Theme.of(context).colorScheme.onPrimary
              : null,
        ),
        child: Row(
          mainAxisSize: MainAxisSize.min,
          children: [
            if (selected) ...[
              Icon(Icons.check, size: tokens.iconSmall),
              SizedBox(width: tokens.space4),
            ],
            Text(slot.startLabel),
          ],
        ),
      ),
    );
  }
}
