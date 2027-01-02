class CustomerProfile {
  const CustomerProfile({
    required this.id,
    required this.email,
    required this.firstName,
    required this.lastName,
    this.phoneNumber,
  });

  final String id;
  final String email;
  final String firstName;
  final String lastName;
  final String? phoneNumber;

  String get displayName => '$firstName $lastName'.trim();

  factory CustomerProfile.fromJson(Map<String, dynamic> json) {
    return CustomerProfile(
      id: json['id'] as String,
      email: json['email'] as String? ?? '',
      firstName: json['firstName'] as String? ?? '',
      lastName: json['lastName'] as String? ?? '',
      phoneNumber: json['phoneNumber'] as String?,
    );
  }
}
