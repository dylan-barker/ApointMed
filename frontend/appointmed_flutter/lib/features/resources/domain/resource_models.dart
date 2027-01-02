import '../../../core/network/json_utils.dart';

class ResourceType {
  const ResourceType({
    required this.id,
    required this.name,
    this.description,
    required this.isActive,
  });

  final String id;
  final String name;
  final String? description;
  final bool isActive;

  factory ResourceType.fromJson(Map<String, dynamic> json) {
    return ResourceType(
      id: json['id'] as String,
      name: json['name'] as String? ?? '',
      description: parseTextOrNull(json['description']),
      isActive: json['isActive'] as bool? ?? true,
    );
  }
}

class ResourceItem {
  const ResourceItem({
    required this.id,
    required this.resourceTypeId,
    required this.resourceTypeName,
    required this.name,
    required this.capacity,
    required this.isActive,
  });

  final String id;
  final String resourceTypeId;
  final String resourceTypeName;
  final String name;
  final int capacity;
  final bool isActive;

  factory ResourceItem.fromJson(Map<String, dynamic> json) {
    return ResourceItem(
      id: json['id'] as String,
      resourceTypeId: json['resourceTypeId'] as String? ?? '',
      resourceTypeName: json['resourceTypeName'] as String? ?? '',
      name: json['name'] as String? ?? '',
      capacity: json['capacity'] as int? ?? 1,
      isActive: json['isActive'] as bool? ?? true,
    );
  }
}
