import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../auth_controller.dart';

Future<bool> confirmSignOut(BuildContext context) async {
  final result = await showDialog<bool>(
    context: context,
    builder: (dialogContext) => AlertDialog(
      title: const Text('Sign out?'),
      content: const Text('You will need to sign in again to use AppointMed.'),
      actions: [
        TextButton(
          onPressed: () => Navigator.of(dialogContext).pop(false),
          child: const Text('Cancel'),
        ),
        FilledButton(
          onPressed: () => Navigator.of(dialogContext).pop(true),
          child: const Text('Sign out'),
        ),
      ],
    ),
  );
  return result ?? false;
}

Future<void> signOutWithConfirmation(
  BuildContext context,
  WidgetRef ref,
) async {
  final confirmed = await confirmSignOut(context);
  if (!confirmed) {
    return;
  }
  try {
    await ref.read(authControllerProvider.notifier).logout();
  } catch (_) {
    // The controller clears the local session even if the request fails.
  }
}
