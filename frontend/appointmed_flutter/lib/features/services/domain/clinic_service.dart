import '../../../core/network/json_utils.dart';

class NamedRef {
  const NamedRef({required this.id, required this.name});

  final String id;
  final String name;

  factory NamedRef.fromJson(Map<String, dynamic> json) {
    return NamedRef(
      id: json['id'] as String,
      name: json['name'] as String? ?? '',
    );
  }
}

class DoctorNameRef {
  const DoctorNameRef({
    required this.id,
    required this.firstName,
    required this.lastName,
  });

  final String id;
  final String firstName;
  final String lastName;

  String get fullName => 'Dr $firstName $lastName'.trim();

  factory DoctorNameRef.fromJson(Map<String, dynamic> json) {
    return DoctorNameRef(
      id: json['id'] as String,
      firstName: json['firstName'] as String? ?? '',
      lastName: json['lastName'] as String? ?? '',
    );
  }
}

class ClinicService {
  const ClinicService({
    required this.id,
    required this.name,
    this.description,
    required this.durationMinutes,
    required this.price,
    required this.isActive,
    required this.requiredResourceTypes,
    required this.doctors,
  });

  final String id;
  final String name;
  final String? description;
  final int durationMinutes;
  final double price;
  final bool isActive;
  final List<NamedRef> requiredResourceTypes;
  final List<DoctorNameRef> doctors;

  factory ClinicService.fromJson(Map<String, dynamic> json) {
    return ClinicService(
      id: json['id'] as String,
      name: json['name'] as String? ?? '',
      description: parseTextOrNull(json['description']),
      durationMinutes: json['durationMinutes'] as int? ?? 0,
      price: parseDouble(json['price'] ?? 0),
      isActive: json['isActive'] as bool? ?? true,
      requiredResourceTypes:
          (json['requiredResourceTypes'] as List? ?? const [])
              .whereType<Map>()
              .map((item) => NamedRef.fromJson(Map<String, dynamic>.from(item)))
              .toList(growable: false),
      doctors: (json['doctors'] as List? ?? const [])
          .whereType<Map>()
          .map(
            (item) => DoctorNameRef.fromJson(Map<String, dynamic>.from(item)),
          )
          .toList(growable: false),
    );
  }
}
