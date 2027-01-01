import 'package:flutter/material.dart';

import '../../app/theme/app_theme.dart';

class AppBrandMark extends StatelessWidget {
  const AppBrandMark({super.key, required this.foreground, this.size = 32});

  final Color foreground;
  final double size;

  @override
  Widget build(BuildContext context) {
    return Container(
      width: size,
      height: size,
      alignment: Alignment.center,
      decoration: BoxDecoration(
        border: Border.all(color: foreground.withValues(alpha: 0.45)),
        borderRadius: BorderRadius.circular(2),
      ),
      child: Text(
        'A',
        style: TextStyle(
          fontFamily: AppTheme.displayFontFamily,
          fontSize: size * 0.62,
          height: 1,
          fontWeight: FontWeight.w600,
          color: foreground,
        ),
      ),
    );
  }
}

class AppBrand extends StatelessWidget {
  const AppBrand({
    super.key,
    required this.foreground,
    this.showWordmark = true,
    this.fontSize = 22,
  });

  final Color foreground;
  final bool showWordmark;
  final double fontSize;

  @override
  Widget build(BuildContext context) {
    final mark = AppBrandMark(foreground: foreground, size: fontSize * 1.5);
    if (!showWordmark) {
      return mark;
    }
    return Row(
      mainAxisSize: MainAxisSize.min,
      children: [
        mark,
        SizedBox(width: fontSize * 0.55),
        Flexible(
          child: Text(
            'ApointMed',
            overflow: TextOverflow.ellipsis,
            style: TextStyle(
              fontFamily: AppTheme.displayFontFamily,
              fontSize: fontSize,
              height: 1.15,
              fontWeight: FontWeight.w600,
              color: foreground,
            ),
          ),
        ),
      ],
    );
  }
}
