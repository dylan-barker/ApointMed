import 'package:flutter/material.dart';

import '../../app/theme/app_tokens.dart';

Future<T?> showAppFormSheet<T>(
  BuildContext context, {
  required String title,
  required Widget child,
}) {
  final tokens = context.tokens;
  final compact = MediaQuery.sizeOf(context).width < 600;
  if (compact) {
    return showModalBottomSheet<T>(
      context: context,
      isScrollControlled: true,
      useSafeArea: true,
      builder: (sheetContext) => Padding(
        padding: EdgeInsets.only(
          bottom: MediaQuery.viewInsetsOf(sheetContext).bottom,
        ),
        child: SingleChildScrollView(
          padding: EdgeInsets.all(tokens.space16),
          child: Column(
            crossAxisAlignment: CrossAxisAlignment.stretch,
            children: [
              Text(title, style: Theme.of(context).textTheme.titleLarge),
              SizedBox(height: tokens.space16),
              child,
            ],
          ),
        ),
      ),
    );
  }
  return showDialog<T>(
    context: context,
    builder: (dialogContext) => AlertDialog(
      title: Text(title),
      content: SizedBox(width: 560, child: SingleChildScrollView(child: child)),
    ),
  );
}
