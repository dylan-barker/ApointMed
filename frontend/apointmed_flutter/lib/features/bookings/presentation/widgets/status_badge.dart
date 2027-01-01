import 'package:flutter/material.dart';

import '../../../../app/theme/app_tokens.dart';
import '../../domain/booking.dart';

class BookingStatusBadge extends StatelessWidget {
  const BookingStatusBadge({super.key, required this.booking});

  final Booking booking;

  @override
  Widget build(BuildContext context) {
    final theme = Theme.of(context);
    final tokens = context.tokens;
    final colors = context.statusColors;
    final (label, icon, pair) = switch (booking.status) {
      BookingStatus.pending => (
        'Awaiting confirmation',
        Icons.hourglass_empty,
        colors.pending,
      ),
      BookingStatus.confirmed => (
        'Confirmed',
        Icons.check_circle,
        colors.confirmed,
      ),
      BookingStatus.cancelled => ('Cancelled', Icons.cancel, colors.cancelled),
      BookingStatus.completed => (
        'Completed',
        Icons.done_all,
        colors.completed,
      ),
      BookingStatus.noShow => ('Missed', Icons.person_off, colors.noShow),
    };

    return Semantics(
      label: 'Status: $label',
      excludeSemantics: true,
      child: Container(
        padding: EdgeInsets.symmetric(
          horizontal: tokens.space8,
          vertical: tokens.space4,
        ),
        decoration: BoxDecoration(
          color: pair.fill,
          borderRadius: BorderRadius.circular(tokens.radiusControl),
          border: Border.all(color: pair.text.withValues(alpha: 0.22)),
        ),
        child: Row(
          mainAxisSize: MainAxisSize.min,
          children: [
            Icon(icon, size: tokens.iconSmall, color: pair.text),
            SizedBox(width: tokens.space4),
            Flexible(
              child: Text(
                label,
                style: theme.textTheme.labelMedium?.copyWith(color: pair.text),
              ),
            ),
          ],
        ),
      ),
    );
  }
}
