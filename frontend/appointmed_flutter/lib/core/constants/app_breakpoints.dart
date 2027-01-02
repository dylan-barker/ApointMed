import 'package:flutter/widgets.dart';

/// Window size classes from docs/design.md. Layout follows the window width,
/// not the device type, so resizing and rotation work.
enum WindowSize {
  mobile,
  tablet,
  desktop;

  static const double tabletBreakpoint = 600;
  static const double desktopBreakpoint = 1024;

  static WindowSize fromWidth(double width) {
    if (width >= desktopBreakpoint) {
      return WindowSize.desktop;
    }
    if (width >= tabletBreakpoint) {
      return WindowSize.tablet;
    }
    return WindowSize.mobile;
  }

  static WindowSize of(BuildContext context) {
    final width = MediaQuery.sizeOf(context).width;
    return fromWidth(width);
  }
}
