enum PrivacyRequestType {
  access('Access', 'Data access'),
  deletion('Deletion', 'Account deletion');

  const PrivacyRequestType(this.apiValue, this.label);

  final String apiValue;
  final String label;

  static PrivacyRequestType fromApi(String value) {
    return values.firstWhere(
      (candidate) => candidate.apiValue == value,
      orElse: () => PrivacyRequestType.access,
    );
  }
}

enum PrivacyRequestStatus {
  received('Received', 'Received'),
  completed('Completed', 'Completed'),
  rejected('Rejected', 'Rejected');

  const PrivacyRequestStatus(this.apiValue, this.label);

  final String apiValue;
  final String label;

  static PrivacyRequestStatus fromApi(String value) {
    return values.firstWhere(
      (candidate) => candidate.apiValue == value,
      orElse: () => PrivacyRequestStatus.received,
    );
  }
}

class PrivacyRequestItem {
  const PrivacyRequestItem({
    required this.id,
    required this.type,
    required this.status,
    required this.createdAtUtc,
    this.resolution,
    this.resolvedAtUtc,
  });

  factory PrivacyRequestItem.fromJson(Map<String, dynamic> json) {
    return PrivacyRequestItem(
      id: json['id'].toString(),
      type: PrivacyRequestType.fromApi(json['type'].toString()),
      status: PrivacyRequestStatus.fromApi(json['status'].toString()),
      resolution: json['resolution'] as String?,
      resolvedAtUtc: json['resolvedAtUtc'] is String
          ? DateTime.parse(json['resolvedAtUtc'] as String).toUtc()
          : null,
      createdAtUtc: DateTime.parse(json['createdAtUtc'] as String).toUtc(),
    );
  }

  final String id;
  final PrivacyRequestType type;
  final PrivacyRequestStatus status;
  final String? resolution;
  final DateTime? resolvedAtUtc;
  final DateTime createdAtUtc;
}

class AdminPrivacyRequestItem {
  const AdminPrivacyRequestItem({
    required this.id,
    required this.userId,
    required this.email,
    required this.firstName,
    required this.lastName,
    required this.type,
    required this.status,
    required this.createdAtUtc,
    this.resolution,
    this.resolvedAtUtc,
  });

  factory AdminPrivacyRequestItem.fromJson(Map<String, dynamic> json) {
    return AdminPrivacyRequestItem(
      id: json['id'].toString(),
      userId: json['userId'].toString(),
      email: json['email'].toString(),
      firstName: json['firstName'].toString(),
      lastName: json['lastName'].toString(),
      type: PrivacyRequestType.fromApi(json['type'].toString()),
      status: PrivacyRequestStatus.fromApi(json['status'].toString()),
      resolution: json['resolution'] as String?,
      resolvedAtUtc: json['resolvedAtUtc'] is String
          ? DateTime.parse(json['resolvedAtUtc'] as String).toUtc()
          : null,
      createdAtUtc: DateTime.parse(json['createdAtUtc'] as String).toUtc(),
    );
  }

  final String id;
  final String userId;
  final String email;
  final String firstName;
  final String lastName;
  final PrivacyRequestType type;
  final PrivacyRequestStatus status;
  final String? resolution;
  final DateTime? resolvedAtUtc;
  final DateTime createdAtUtc;

  String get fullName => '$firstName $lastName'.trim();
}
