import 'dart:async';

import 'package:app_links/app_links.dart';

/// Wraps platform deep links so tests can supply links directly.
abstract interface class DeepLinkService {
  Future<Uri?> getInitialLink();
  Stream<Uri> get links;
}

class AppLinksDeepLinkService implements DeepLinkService {
  AppLinksDeepLinkService({AppLinks? appLinks})
    : _appLinks = appLinks ?? AppLinks();

  final AppLinks _appLinks;

  @override
  Future<Uri?> getInitialLink() => _appLinks.getInitialLink();

  @override
  Stream<Uri> get links => _appLinks.uriLinkStream;
}
