import 'json_utils.dart';

class PagedResult<T> {
  const PagedResult({
    required this.items,
    required this.page,
    required this.pageSize,
    required this.totalCount,
    required this.totalPages,
  });

  final List<T> items;
  final int page;
  final int pageSize;
  final int totalCount;
  final int totalPages;

  factory PagedResult.fromJson(
    dynamic data,
    T Function(Map<String, dynamic> json) decodeItem,
  ) {
    final json = decodeMap(data);
    final items = (json['items'] as List? ?? const [])
        .whereType<Map>()
        .map((item) => decodeItem(Map<String, dynamic>.from(item)))
        .toList(growable: false);
    return PagedResult(
      items: items,
      page: json['page'] as int? ?? 1,
      pageSize: json['pageSize'] as int? ?? items.length,
      totalCount: json['totalCount'] as int? ?? items.length,
      totalPages: json['totalPages'] as int? ?? 0,
    );
  }
}
