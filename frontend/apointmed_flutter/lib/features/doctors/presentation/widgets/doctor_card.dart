import 'package:flutter/material.dart';

import '../../../../app/theme/app_tokens.dart';
import '../../../../core/widgets/app_card.dart';
import '../../domain/doctor.dart';

class DoctorCard extends StatelessWidget {
  const DoctorCard({
    super.key,
    required this.doctor,
    this.onTap,
    this.trailing,
  });

  final Doctor doctor;
  final VoidCallback? onTap;
  final Widget? trailing;

  @override
  Widget build(BuildContext context) {
    final theme = Theme.of(context);
    final tokens = context.tokens;
    final initials =
        '${doctor.firstName.isNotEmpty ? doctor.firstName[0] : ''}'
        '${doctor.lastName.isNotEmpty ? doctor.lastName[0] : ''}';

    return AppCard(
      onTap: onTap,
      child: Row(
        crossAxisAlignment: CrossAxisAlignment.start,
        children: [
          CircleAvatar(
            radius: tokens.space24,
            backgroundColor: theme.colorScheme.primaryContainer,
            child: Text(
              initials.toUpperCase(),
              style: theme.textTheme.titleMedium?.copyWith(
                color: theme.colorScheme.onPrimaryContainer,
              ),
            ),
          ),
          SizedBox(width: tokens.space16),
          Expanded(
            child: Column(
              crossAxisAlignment: CrossAxisAlignment.start,
              children: [
                Text(doctor.fullName, style: theme.textTheme.titleLarge),
                if (doctor.specialties.isNotEmpty) ...[
                  SizedBox(height: tokens.space4),
                  Text(
                    doctor.specialties.map((s) => s.name).join(', '),
                    style: theme.textTheme.bodyMedium?.copyWith(
                      color: theme.colorScheme.onSurfaceVariant,
                    ),
                  ),
                ],
                if (doctor.bio != null) ...[
                  SizedBox(height: tokens.space8),
                  Text(
                    doctor.bio!,
                    maxLines: 2,
                    overflow: TextOverflow.ellipsis,
                    style: theme.textTheme.bodySmall,
                  ),
                ],
                if (doctor.phoneNumber != null ||
                    doctor.practiceNumber != null) ...[
                  SizedBox(height: tokens.space8),
                  Text(
                    [
                      if (doctor.phoneNumber != null) doctor.phoneNumber!,
                      if (doctor.practiceNumber != null)
                        'Practice ${doctor.practiceNumber}',
                    ].join(' · '),
                    style: theme.textTheme.bodySmall,
                  ),
                ],
              ],
            ),
          ),
          if (trailing != null) ...[SizedBox(width: tokens.space8), trailing!],
        ],
      ),
    );
  }
}
