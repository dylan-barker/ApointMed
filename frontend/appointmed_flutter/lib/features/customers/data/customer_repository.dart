import '../../../core/network/api_client.dart';
import '../../../core/network/json_utils.dart';
import '../domain/customer_profile.dart';

class CustomerRepository {
  CustomerRepository(this._client);

  final ApiClient _client;

  Future<CustomerProfile> getMyProfile() {
    return _client.get<CustomerProfile>(
      '/api/customers/me',
      decoder: (data) => CustomerProfile.fromJson(decodeMap(data)),
    );
  }

  Future<CustomerProfile> updateProfile({
    required String id,
    required String email,
    required String firstName,
    required String lastName,
    String? phoneNumber,
  }) {
    return _client.put<CustomerProfile>(
      '/api/customers/$id',
      data: {
        'email': email.trim(),
        'firstName': firstName.trim(),
        'lastName': lastName.trim(),
        'phoneNumber': phoneNumber?.trim().isEmpty ?? true
            ? null
            : phoneNumber!.trim(),
      },
      decoder: (data) => CustomerProfile.fromJson(decodeMap(data)),
    );
  }
}
