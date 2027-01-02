import '../../../core/network/json_utils.dart';

class SpecialtyRef {
  const SpecialtyRef({required this.id, required this.name});

  final String id;
  final String name;

  factory SpecialtyRef.fromJson(Map<String, dynamic> json) {
    return SpecialtyRef(
      id: json['id'] as String,
      name: json['name'] as String? ?? '',
    );
  }
}

class DoctorServiceOption {
  const DoctorServiceOption({
    required this.id,
    required this.name,
    required this.durationMinutes,
    required this.price,
    required this.isActive,
  });

  final String id;
  final String name;
  final int durationMinutes;
  final double price;
  final bool isActive;

  factory DoctorServiceOption.fromJson(Map<String, dynamic> json) {
    return DoctorServiceOption(
      id: json['id'] as String,
      name: json['name'] as String? ?? '',
      durationMinutes: json['durationMinutes'] as int? ?? 0,
      price: parseDouble(json['price'] ?? 0),
      isActive: json['isActive'] as bool? ?? false,
    );
  }
}

class Doctor {
  const Doctor({
    required this.id,
    required this.email,
    required this.firstName,
    required this.lastName,
    required this.capacity,
    required this.isActive,
    required this.specialties,
    required this.services,
    this.phoneNumber,
    this.practiceNumber,
    this.bio,
    this.userId,
  });

  final String id;
  final String email;
  final String firstName;
  final String lastName;
  final String? phoneNumber;
  final String? practiceNumber;
  final String? bio;
  final int capacity;
  final bool isActive;
  final List<SpecialtyRef> specialties;
  final List<DoctorServiceOption> services;
  final String? userId;

  String get fullName => 'Dr $firstName $lastName'.trim();

  List<DoctorServiceOption> get activeServices =>
      services.where((service) => service.isActive).toList(growable: false);

  factory Doctor.fromJson(Map<String, dynamic> json) {
    return Doctor(
      id: json['id'] as String,
      email: json['email'] as String? ?? '',
      firstName: json['firstName'] as String? ?? '',
      lastName: json['lastName'] as String? ?? '',
      phoneNumber: parseTextOrNull(json['phoneNumber']),
      practiceNumber: parseTextOrNull(json['practiceNumber']),
      bio: parseTextOrNull(json['bio']),
      capacity: json['capacity'] as int? ?? 1,
      isActive: json['isActive'] as bool? ?? true,
      specialties: (json['specialties'] as List? ?? const [])
          .whereType<Map>()
          .map((item) => SpecialtyRef.fromJson(Map<String, dynamic>.from(item)))
          .toList(growable: false),
      services: (json['services'] as List? ?? const [])
          .whereType<Map>()
          .map(
            (item) =>
                DoctorServiceOption.fromJson(Map<String, dynamic>.from(item)),
          )
          .toList(growable: false),
      userId: parseTextOrNull(json['userId']),
    );
  }
}

class Specialty {
  const Specialty({
    required this.id,
    required this.name,
    this.description,
    required this.isActive,
  });

  final String id;
  final String name;
  final String? description;
  final bool isActive;

  factory Specialty.fromJson(Map<String, dynamic> json) {
    return Specialty(
      id: json['id'] as String,
      name: json['name'] as String? ?? '',
      description: parseTextOrNull(json['description']),
      isActive: json['isActive'] as bool? ?? true,
    );
  }
}
