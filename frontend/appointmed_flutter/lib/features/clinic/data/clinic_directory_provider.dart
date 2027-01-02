import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../../doctors/data/doctor_providers.dart';
import '../../services/data/service_providers.dart';
import '../domain/clinic_directory.dart';

final clinicDirectoryProvider = FutureProvider<ClinicDirectory>((ref) async {
  final doctors = await ref.watch(doctorsProvider.future);
  final services = await ref.watch(servicesProvider.future);
  return ClinicDirectory(doctors: doctors, services: services);
});
