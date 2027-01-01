import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../../authentication/data/authentication_providers.dart';
import '../domain/customer_profile.dart';
import 'customer_repository.dart';

final customerRepositoryProvider = Provider<CustomerRepository>((ref) {
  return CustomerRepository(ref.watch(authorizedApiClientProvider));
});

final patientProfileProvider =
    AsyncNotifierProvider<PatientProfileController, CustomerProfile>(
      PatientProfileController.new,
    );

class PatientProfileController extends AsyncNotifier<CustomerProfile> {
  CustomerRepository get _repository => ref.read(customerRepositoryProvider);

  @override
  Future<CustomerProfile> build() => _repository.getMyProfile();

  Future<CustomerProfile> saveProfile({
    required String email,
    required String firstName,
    required String lastName,
    String? phoneNumber,
  }) async {
    final current = state.value;
    if (current == null) {
      throw StateError('Profile has not loaded yet.');
    }
    final updated = await _repository.updateProfile(
      id: current.id,
      email: email,
      firstName: firstName,
      lastName: lastName,
      phoneNumber: phoneNumber,
    );
    state = AsyncData(updated);
    return updated;
  }
}
