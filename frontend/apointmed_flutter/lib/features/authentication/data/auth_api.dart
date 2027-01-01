import '../../../core/errors/api_exception.dart';
import '../../../core/network/api_client.dart';
import 'models/auth_requests.dart';
import 'models/auth_response.dart';
import 'models/current_user.dart';

class AuthApi {
  AuthApi({required this.publicClient, required this.authorizedClient});

  final ApiClient publicClient;
  final ApiClient authorizedClient;

  Future<AuthResponse> login(LoginRequest request) {
    return publicClient.post<AuthResponse>(
      '/api/auth/login',
      data: request.toJson(),
      decoder: (data) => AuthResponse.fromJson(_decodeMap(data)),
    );
  }

  Future<AuthResponse> register(RegisterRequest request) {
    return publicClient.post<AuthResponse>(
      '/api/auth/register',
      data: request.toJson(),
      decoder: (data) => AuthResponse.fromJson(_decodeMap(data)),
    );
  }

  Future<void> logout(String refreshToken) {
    return authorizedClient.post<void>(
      '/api/auth/logout',
      data: LogoutRequest(refreshToken: refreshToken).toJson(),
      decoder: (_) {},
    );
  }

  Future<CurrentUser> getCurrentUser() {
    return authorizedClient.get<CurrentUser>(
      '/api/auth/me',
      decoder: (data) => CurrentUser.fromJson(_decodeMap(data)),
    );
  }

  Future<void> forgotPassword(ForgotPasswordRequest request) {
    return publicClient.post<void>(
      '/api/auth/forgot-password',
      data: request.toJson(),
      decoder: (_) {},
    );
  }

  Future<void> resetPassword(ResetPasswordRequest request) {
    return publicClient.post<void>(
      '/api/auth/reset-password',
      data: request.toJson(),
      decoder: (_) {},
    );
  }

  Map<String, dynamic> _decodeMap(dynamic data) {
    if (data is Map) {
      return Map<String, dynamic>.from(data);
    }
    throw const ApiException(
      kind: ApiErrorKind.unknown,
      code: 'invalid_response',
      message: 'The server returned an unexpected response.',
    );
  }
}
