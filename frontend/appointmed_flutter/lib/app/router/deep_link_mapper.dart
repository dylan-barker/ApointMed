/// Maps an incoming `appointmed://reset-password?email=...&token=...` link to
/// the in-app route. Returns null for links the app does not handle.
String? resetPasswordLocationFromUri(Uri uri) {
  final host = uri.host.toLowerCase();
  final path = uri.path.toLowerCase();
  final isResetPassword = host == 'reset-password' || path == '/reset-password';
  if (!isResetPassword) {
    return null;
  }

  final email = uri.queryParameters['email'];
  final token = uri.queryParameters['token'];
  return Uri(
    path: '/reset-password',
    queryParameters: {
      if (email != null && email.isNotEmpty) 'email': email,
      if (token != null && token.isNotEmpty) 'token': token,
    },
  ).toString();
}
