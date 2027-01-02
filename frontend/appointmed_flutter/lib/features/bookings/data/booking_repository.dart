import '../../../core/network/api_client.dart';
import '../../../core/network/json_utils.dart';
import '../../../core/network/paged_result.dart';
import '../domain/booking.dart';

class BookingRepository {
  BookingRepository(this._client);

  final ApiClient _client;

  Future<PagedResult<Booking>> list({
    BookingScope scope = BookingScope.all,
    String? status,
    String? from,
    String? to,
    int page = 1,
    int pageSize = 100,
  }) {
    return _client.get<PagedResult<Booking>>(
      scope.path,
      queryParameters: {
        'status': ?status,
        'from': ?from,
        'to': ?to,
        'page': page,
        'pageSize': pageSize,
      },
      decoder: (data) => PagedResult.fromJson(data, Booking.fromJson),
    );
  }

  Future<Booking> getById(String id) {
    return _client.get<Booking>(
      '/api/bookings/$id',
      decoder: (data) => Booking.fromJson(decodeMap(data)),
    );
  }

  Future<List<Booking>> listAll({
    BookingScope scope = BookingScope.all,
    String? status,
    String? from,
    String? to,
  }) async {
    final items = <Booking>[];
    var page = 1;
    while (true) {
      final result = await list(
        scope: scope,
        status: status,
        from: from,
        to: to,
        page: page,
      );
      items.addAll(result.items);
      if (result.items.isEmpty || page >= result.totalPages) {
        return items;
      }
      page++;
    }
  }

  Future<Booking> create({
    required String doctorId,
    required String serviceId,
    required DateTime startDateTimeUtc,
    required String idempotencyKey,
    String? notes,
  }) {
    final trimmed = notes?.trim();
    return _client.post<Booking>(
      '/api/bookings',
      headers: {'Idempotency-Key': idempotencyKey},
      data: {
        'doctorId': doctorId,
        'serviceId': serviceId,
        'startDateTimeUtc': startDateTimeUtc.toUtc().toIso8601String(),
        'notes': trimmed == null || trimmed.isEmpty ? null : trimmed,
      },
      decoder: (data) => Booking.fromJson(decodeMap(data)),
    );
  }

  Future<Booking> update({
    required String id,
    required DateTime startDateTimeUtc,
    String? notes,
  }) {
    return _client.put<Booking>(
      '/api/bookings/$id',
      data: {
        'startDateTimeUtc': startDateTimeUtc.toUtc().toIso8601String(),
        'notes': ?notes,
      },
      decoder: (data) => Booking.fromJson(decodeMap(data)),
    );
  }

  Future<Booking> cancel(String id, {CancellationReason? reason}) {
    return _client.post<Booking>(
      '/api/bookings/$id/cancel',
      data: {'reason': ?reason?.apiValue},
      decoder: (data) => Booking.fromJson(decodeMap(data)),
    );
  }

  Future<Booking> confirm(String id) => _action(id, 'confirm');

  Future<Booking> complete(String id) => _action(id, 'complete');

  Future<Booking> markNoShow(String id) => _action(id, 'no-show');

  Future<Booking> _action(String id, String action) {
    return _client.post<Booking>(
      '/api/bookings/$id/$action',
      decoder: (data) => Booking.fromJson(decodeMap(data)),
    );
  }
}
