import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../../authentication/data/authentication_providers.dart';
import '../domain/doctor.dart';
import 'doctor_repository.dart';

final doctorRepositoryProvider = Provider<DoctorRepository>((ref) {
  return DoctorRepository(ref.watch(authorizedApiClientProvider));
});

final doctorsProvider = FutureProvider<List<Doctor>>((ref) {
  return ref.watch(doctorRepositoryProvider).search();
});

final doctorProvider = FutureProvider.family<Doctor, String>((ref, id) {
  return ref.watch(doctorRepositoryProvider).getById(id);
});

final specialtiesProvider = FutureProvider<List<Specialty>>((ref) {
  return ref.watch(doctorRepositoryProvider).listSpecialties();
});
