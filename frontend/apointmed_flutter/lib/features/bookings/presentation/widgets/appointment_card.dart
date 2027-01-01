import 'package:flutter/material.dart';

import '../../../../app/theme/app_tokens.dart';
import '../../../../core/utils/clinic_time.dart';
import '../../../../core/widgets/app_card.dart';
import '../../domain/booking.dart';
import 'status_badge.dart';

class AppointmentCard extends StatelessWidget {
  const AppointmentCard({
    super.key,
    required this.booking,
    required this.timeZoneId,
    required this.doctorName,
    required this.serviceName,
    this.onTap,
  });

  final Booking booking;
  final String timeZoneId;
  final String doctorName;
  final String serviceName;
  final VoidCallback? onTap;

  @override
  Widget build(BuildContext context) {
    final theme = Theme.of(context);
    final tokens = context.tokens;
    final local = ClinicTime.fromUtc(booking.startDateTimeUtc, timeZoneId);

    return AppCard(
      onTap: onTap,
      child: Row(
        crossAxisAlignment: CrossAxisAlignment.start,
        children: [
          SizedBox(
            width: 64,
            child: Column(
              children: [
                Text('${local.day}', style: theme.textTheme.headlineSmall),
                Text(
                  _month(local.month),
                  style: theme.textTheme.labelMedium?.copyWith(
                    color: theme.colorScheme.onSurfaceVariant,
                  ),
                ),
                SizedBox(height: tokens.space4),
                Text(_weekday(local.weekday), style: theme.textTheme.bodySmall),
              ],
            ),
          ),
          SizedBox(width: tokens.space16),
          Expanded(
            child: Column(
              crossAxisAlignment: CrossAxisAlignment.start,
              children: [
                Text(ClinicTime.time(local), style: theme.textTheme.titleLarge),
                SizedBox(height: tokens.space4),
                Text(doctorName, style: theme.textTheme.titleMedium),
                Text(serviceName, style: theme.textTheme.bodyMedium),
                SizedBox(height: tokens.space12),
                BookingStatusBadge(booking: booking),
                if (booking.isExpired) ...[
                  SizedBox(height: tokens.space8),
                  Text(
                    'The request expired before it was confirmed.',
                    style: theme.textTheme.bodySmall,
                  ),
                ],
              ],
            ),
          ),
          if (onTap != null)
            Icon(
              Icons.chevron_right,
              color: theme.colorScheme.onSurfaceVariant,
            ),
        ],
      ),
    );
  }

  static String _month(int month) => const [
    'Jan',
    'Feb',
    'Mar',
    'Apr',
    'May',
    'Jun',
    'Jul',
    'Aug',
    'Sep',
    'Oct',
    'Nov',
    'Dec',
  ][month - 1];

  static String _weekday(int weekday) =>
      const ['', 'Mon', 'Tue', 'Wed', 'Thu', 'Fri', 'Sat', 'Sun'][weekday];
}
