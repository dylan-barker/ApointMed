enum AppEnvironment { dev, staging, production }

/// Build-time configuration supplied with `--dart-define-from-file`.
class AppConfig {
  const AppConfig({required this.environment, required this.apiBaseUrl});

  final AppEnvironment environment;
  final Uri apiBaseUrl;

  static const String _envName = String.fromEnvironment(
    'APP_ENV',
    defaultValue: 'dev',
  );
  static const String _apiBaseUrl = String.fromEnvironment('API_BASE_URL');

  factory AppConfig.fromEnvironment() {
    final environment = switch (_envName) {
      'dev' => AppEnvironment.dev,
      'staging' => AppEnvironment.staging,
      'production' => AppEnvironment.production,
      _ => throw ArgumentError.value(
        _envName,
        'APP_ENV',
        'Expected dev, staging or production',
      ),
    };

    return AppConfig(
      environment: environment,
      apiBaseUrl: _resolveApiBaseUrl(environment),
    );
  }

  static Uri _resolveApiBaseUrl(AppEnvironment environment) {
    if (_apiBaseUrl.isNotEmpty) {
      final uri = Uri.tryParse(_apiBaseUrl);
      if (uri == null || !uri.hasScheme || uri.host.isEmpty) {
        throw FormatException(
          'API_BASE_URL must be an absolute URL, got "$_apiBaseUrl".',
        );
      }
      return uri;
    }

    if (environment == AppEnvironment.dev) {
      return Uri.parse('http://localhost:5080');
    }

    throw StateError(
      'API_BASE_URL must be set for $environment builds. '
      'Run with --dart-define-from-file=config/${environment.name}.json.',
    );
  }
}
