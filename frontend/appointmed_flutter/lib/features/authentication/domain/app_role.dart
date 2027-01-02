/// Roles issued by the API (`Patient`, `Doctor`, `Administrator`).
enum AppRole {
  patient('Patient'),
  doctor('Doctor'),
  administrator('Administrator');

  const AppRole(this.apiValue);

  final String apiValue;

  static AppRole? tryParse(String value) {
    final normalized = value.trim().toLowerCase();
    for (final role in AppRole.values) {
      if (role.apiValue.toLowerCase() == normalized) {
        return role;
      }
    }
    return null;
  }
}
