import '../../doctors/domain/doctor.dart';
import '../../services/domain/clinic_service.dart';

class ClinicDirectory {
  const ClinicDirectory({required this.doctors, required this.services});

  final List<Doctor> doctors;
  final List<ClinicService> services;

  String doctorName(String id) {
    for (final doctor in doctors) {
      if (doctor.id == id) {
        return doctor.fullName;
      }
    }
    return 'Doctor';
  }

  String serviceName(String id) {
    for (final service in services) {
      if (service.id == id) {
        return service.name;
      }
    }
    return 'Service';
  }
}
