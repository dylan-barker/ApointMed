import 'dart:async';
import 'dart:convert';

import 'package:apointmed_flutter/core/utils/clinic_time.dart';
import 'package:dio/dio.dart';

import 'fake_http_adapter.dart';

/// In-memory API stand-in for Phase 8 widget and flow tests.
class FakeClinicBackend {
  FakeClinicBackend({this.seedClinic = true}) {
    customerProfile = {
      'id': 'cust-1',
      'email': 'patient@example.com',
      'firstName': 'Pia',
      'lastName': 'Patient',
      'phoneNumber': '0821234567',
    };
    if (seedClinic) {
      seedSampleClinic();
    }
  }

  final bool seedClinic;
  String timeZoneId = 'Africa/Johannesburg';
  final List<Map<String, dynamic>> doctors = [];
  final List<Map<String, dynamic>> services = [];
  final List<Map<String, dynamic>> specialties = [];
  final List<Map<String, dynamic>> resources = [];
  final List<Map<String, dynamic>> resourceTypes = [];
  final Map<String, List<Map<String, dynamic>>> workingHours = {};
  final List<Map<String, dynamic>> bookings = [];
  final Map<String, Map<String, dynamic>> _idempotency = {};
  final List<RequestOptions> requests = [];

  late Map<String, dynamic> customerProfile;
  bool failNextBookingCreate = false;
  int _sequence = 0;

  void seedSampleClinic() {
    specialties.add({
      'id': 'spec-1',
      'name': 'General practice',
      'description': 'Family medicine',
      'isActive': true,
    });
    services.add({
      'id': 'svc-1',
      'name': 'Consultation',
      'description': 'Standard appointment',
      'durationMinutes': 30,
      'price': 450.0,
      'isActive': true,
      'requiredResourceTypes': <Map<String, dynamic>>[],
      'doctors': [
        {'id': 'doc-1', 'firstName': 'Nandi', 'lastName': 'Naidoo'},
      ],
      'createdAtUtc': DateTime.utc(2026, 1, 1).toIso8601String(),
      'updatedAtUtc': DateTime.utc(2026, 1, 1).toIso8601String(),
    });
    doctors.add({
      'id': 'doc-1',
      'userId': 'doctor-user-1',
      'email': 'nandi@example.com',
      'firstName': 'Nandi',
      'lastName': 'Naidoo',
      'phoneNumber': '0825550101',
      'practiceNumber': 'MP123456',
      'bio': 'Experienced family doctor.',
      'capacity': 1,
      'isActive': true,
      'specialties': [
        {'id': 'spec-1', 'name': 'General practice'},
      ],
      'services': [
        {
          'id': 'svc-1',
          'name': 'Consultation',
          'durationMinutes': 30,
          'price': 450.0,
          'isActive': true,
        },
      ],
      'createdAtUtc': DateTime.utc(2026, 1, 1).toIso8601String(),
      'updatedAtUtc': DateTime.utc(2026, 1, 1).toIso8601String(),
    });
  }

  /// Simulates another patient taking a slot before this request submits.
  Map<String, dynamic> addExternalBooking({
    required String date,
    required String time,
    String doctorId = 'doc-1',
    String serviceId = 'svc-1',
    String status = 'Confirmed',
  }) {
    final service = _findBy(services, serviceId)!;
    final start = ClinicTime.toUtc(date, time, timeZoneId);
    final end = start.add(Duration(minutes: service['durationMinutes'] as int));
    final booking = {
      'id': 'external-${++_sequence}',
      'customerId': 'cust-other',
      'doctorId': doctorId,
      'serviceId': serviceId,
      'startDateTimeUtc': start.toIso8601String(),
      'endDateTimeUtc': end.toIso8601String(),
      'status': status,
      'notes': null,
      'priceAtBooking': service['price'],
      'doctorCapacityUnit': 1,
      'pendingExpiresAtUtc': null,
      'cancellationReason': null,
      'cancelledAtUtc': null,
      'createdAtUtc': DateTime.now().toUtc().toIso8601String(),
      'updatedAtUtc': DateTime.now().toUtc().toIso8601String(),
      'resources': <Map<String, dynamic>>[],
    };
    bookings.add(booking);
    return booking;
  }

  Future<ResponseBody> handle(RequestOptions options) async {
    requests.add(options);
    final method = options.method.toUpperCase();
    final path = options.path;
    final query = options.queryParameters;

    if (method == 'GET' && path == '/api/clinic/time-zone') {
      return jsonResponse({'timeZoneId': timeZoneId});
    }
    if (method == 'GET' && path == '/api/customers/me') {
      return jsonResponse(customerProfile);
    }
    if (method == 'PUT' && path.startsWith('/api/customers/')) {
      final body = _body(options);
      customerProfile = {
        ...customerProfile,
        'email': body['email'],
        'firstName': body['firstName'],
        'lastName': body['lastName'],
        'phoneNumber': body['phoneNumber'],
      };
      return jsonResponse(customerProfile);
    }
    if (method == 'GET' && path == '/api/doctors') {
      return _doctorsList(query);
    }
    if (method == 'POST' && path == '/api/doctors') {
      return _createDoctor(options);
    }
    if (method == 'GET' && path == '/api/specialties') {
      return _paged(specialties, options);
    }
    if (method == 'POST' && path == '/api/specialties') {
      final body = _body(options);
      final item = {
        'id': 'spec-${++_sequence}',
        'name': body['name'],
        'description': body['description'],
        'isActive': true,
        'createdAtUtc': DateTime.now().toUtc().toIso8601String(),
        'updatedAtUtc': DateTime.now().toUtc().toIso8601String(),
      };
      specialties.add(item);
      return jsonResponse(item, statusCode: 201);
    }
    if (method == 'GET' && path == '/api/services') {
      return _paged(services, options);
    }
    if (method == 'POST' && path == '/api/services') {
      return _createService(options);
    }
    if (method == 'GET' && path == '/api/resource-types') {
      return _paged(resourceTypes, options);
    }
    if (method == 'POST' && path == '/api/resource-types') {
      final body = _body(options);
      final item = {
        'id': 'type-${++_sequence}',
        'name': body['name'],
        'description': body['description'],
        'isActive': true,
        'createdAtUtc': DateTime.now().toUtc().toIso8601String(),
        'updatedAtUtc': DateTime.now().toUtc().toIso8601String(),
      };
      resourceTypes.add(item);
      return jsonResponse(item, statusCode: 201);
    }
    if (method == 'GET' && path == '/api/resources') {
      return _paged(resources, options);
    }
    if (method == 'POST' && path == '/api/resources') {
      final body = _body(options);
      final type = resourceTypes.firstWhere(
        (type) => type['id'] == body['resourceTypeId'],
      );
      final item = {
        'id': 'res-${++_sequence}',
        'resourceTypeId': type['id'],
        'resourceTypeName': type['name'],
        'name': body['name'],
        'capacity': body['capacity'],
        'isActive': true,
        'createdAtUtc': DateTime.now().toUtc().toIso8601String(),
        'updatedAtUtc': DateTime.now().toUtc().toIso8601String(),
      };
      resources.add(item);
      return jsonResponse(item, statusCode: 201);
    }
    final workingHoursMatch = RegExp(r'^/api/doctors/([^/]+)/working-hours$')
        .firstMatch(path);
    if (workingHoursMatch != null) {
      final doctorId = workingHoursMatch.group(1)!;
      if (method == 'GET') {
        return jsonResponse(workingHours[doctorId] ?? const []);
      }
      if (method == 'POST') {
        final body = _body(options);
        final item = {
          'id': 'wh-${++_sequence}',
          'doctorId': doctorId,
          'dayOfWeek': body['dayOfWeek'],
          'startTime': body['startTime'],
          'endTime': body['endTime'],
          'isActive': true,
          'createdAtUtc': DateTime.now().toUtc().toIso8601String(),
          'updatedAtUtc': DateTime.now().toUtc().toIso8601String(),
        };
        workingHours.putIfAbsent(doctorId, () => []).add(item);
        return jsonResponse(item, statusCode: 201);
      }
    }
    final workingHourMatch = RegExp(
      r'^/api/doctors/([^/]+)/working-hours/([^/]+)$',
    ).firstMatch(path);
    if (workingHourMatch != null && method == 'DELETE') {
      final doctorId = workingHourMatch.group(1)!;
      final id = workingHourMatch.group(2)!;
      for (final hour in workingHours[doctorId] ?? const []) {
        if (hour['id'] == id) {
          hour['isActive'] = false;
        }
      }
      return jsonResponse(null, statusCode: 204);
    }
    final doctorMatch = RegExp(r'^/api/doctors/([^/]+)$').firstMatch(path);
    if (doctorMatch != null && method == 'GET') {
      final doctor = _findBy(doctors, doctorMatch.group(1)!);
      return doctor == null
          ? _problem(404, 'doctor_not_found', 'Doctor not found.')
          : jsonResponse(doctor);
    }
    if (method == 'GET' && path == '/api/availability/dates') {
      return _availabilityDates(query);
    }
    if (method == 'GET' && path == '/api/availability/slots') {
      return _availabilitySlots(query);
    }
    if (method == 'GET' &&
        (path == '/api/bookings' ||
            path == '/api/bookings/upcoming' ||
            path == '/api/bookings/past' ||
            path == '/api/bookings/history')) {
      return _bookingsList(path, query);
    }
    if (method == 'POST' && path == '/api/bookings') {
      return _createBooking(options);
    }
    final bookingAction = RegExp(
      r'^/api/bookings/([^/]+)/(confirm|complete|no-show|cancel)$',
    ).firstMatch(path);
    if (bookingAction != null && method == 'POST') {
      return _bookingAction(
        bookingAction.group(1)!,
        bookingAction.group(2)!,
        _body(options),
      );
    }
    final bookingMatch = RegExp(r'^/api/bookings/([^/]+)$').firstMatch(path);
    if (bookingMatch != null) {
      final booking = _findBy(bookings, bookingMatch.group(1)!);
      if (booking == null) {
        return _problem(404, 'booking_not_found', 'Booking not found.');
      }
      if (method == 'GET') {
        return jsonResponse(booking);
      }
      if (method == 'PUT') {
        final body = _body(options);
        final start = DateTime.parse(body['startDateTimeUtc'] as String)
            .toUtc();
        final service = _findBy(services, booking['serviceId'] as String)!;
        booking['startDateTimeUtc'] = start.toIso8601String();
        booking['endDateTimeUtc'] = start
            .add(Duration(minutes: service['durationMinutes'] as int))
            .toIso8601String();
        booking['status'] = 'Pending';
        booking['updatedAtUtc'] = DateTime.now().toUtc().toIso8601String();
        return jsonResponse(booking);
      }
    }
    return _problem(404, 'not_found', 'No fake route for $method $path.');
  }

  ResponseBody _problem(int status, String code, String detail) {
    return problemResponse(status: status, code: code, detail: detail);
  }

  Map<String, dynamic> _body(RequestOptions options) {
    final data = options.data;
    if (data is Map) {
      return Map<String, dynamic>.from(data);
    }
    if (data is String && data.isNotEmpty) {
      return Map<String, dynamic>.from(jsonDecode(data) as Map);
    }
    return <String, dynamic>{};
  }

  Map<String, dynamic>? _findBy(List<Map<String, dynamic>> items, String id) {
    for (final item in items) {
      if (item['id'] == id) {
        return item;
      }
    }
    return null;
  }

  ResponseBody _paged(
    List<Map<String, dynamic>> items,
    RequestOptions options,
  ) {
    final page = int.tryParse('${options.queryParameters['page'] ?? 1}') ?? 1;
    final pageSize =
        int.tryParse('${options.queryParameters['pageSize'] ?? 20}') ?? 20;
    final start = (page - 1) * pageSize;
    final pageItems = items.skip(start).take(pageSize).toList();
    return jsonResponse({
      'items': pageItems,
      'page': page,
      'pageSize': pageSize,
      'totalCount': items.length,
      'totalPages': (items.length / pageSize).ceil(),
      'hasPreviousPage': page > 1,
      'hasNextPage': start + pageSize < items.length,
    });
  }

  ResponseBody _doctorsList(Map<String, dynamic> query) {
    var items = doctors;
    final search = (query['search'] as String?)?.toLowerCase() ?? '';
    if (search.isNotEmpty) {
      items = items.where((doctor) {
        final haystack = [
          doctor['firstName'],
          doctor['lastName'],
          ...(doctor['specialties'] as List).map((s) => (s as Map)['name']),
        ].join(' ').toLowerCase();
        return haystack.contains(search);
      }).toList();
    }
    final isActive = query['isActive'];
    if (isActive != null) {
      final active = '$isActive'.toLowerCase() == 'true';
      items = items.where((doctor) => doctor['isActive'] == active).toList();
    }
    final specialtyId = query['specialtyId'];
    if (specialtyId != null) {
      items = items
          .where(
            (doctor) => (doctor['specialties'] as List).any(
              (specialty) => (specialty as Map)['id'] == specialtyId,
            ),
          )
          .toList();
    }
    return _paged(items, _optionsWithQuery(query));
  }

  RequestOptions _optionsWithQuery(Map<String, dynamic> query) =>
      RequestOptions(path: '/api/doctors', queryParameters: query);

  ResponseBody _createDoctor(RequestOptions options) {
    final body = _body(options);
    final doctor = {
      'id': 'doc-${++_sequence}',
      'userId': 'doctor-user-$_sequence',
      'email': body['email'],
      'firstName': body['firstName'],
      'lastName': body['lastName'],
      'phoneNumber': body['phoneNumber'],
      'practiceNumber': body['practiceNumber'],
      'bio': body['bio'],
      'capacity': body['capacity'],
      'isActive': true,
      'specialties': [
        for (final id in (body['specialtyIds'] as List? ?? const []))
          if (_findBy(specialties, id as String) case final specialty?)
            {'id': specialty['id'], 'name': specialty['name']},
      ],
      'services': [
        for (final id in (body['serviceIds'] as List? ?? const []))
          if (_findBy(services, id as String) case final service?)
            {
              'id': service['id'],
              'name': service['name'],
              'durationMinutes': service['durationMinutes'],
              'price': service['price'],
              'isActive': service['isActive'],
            },
      ],
      'createdAtUtc': DateTime.now().toUtc().toIso8601String(),
      'updatedAtUtc': DateTime.now().toUtc().toIso8601String(),
    };
    doctors.add(doctor);
    return jsonResponse(doctor, statusCode: 201);
  }

  ResponseBody _createService(RequestOptions options) {
    final body = _body(options);
    final item = {
      'id': 'svc-${++_sequence}',
      'name': body['name'],
      'description': body['description'],
      'durationMinutes': body['durationMinutes'],
      'price': body['price'],
      'isActive': true,
      'requiredResourceTypes': [
        for (final id in (body['requiredResourceTypeIds'] as List? ?? const []))
          if (_findBy(resourceTypes, id as String) case final type?)
            {'id': type['id'], 'name': type['name']},
      ],
      'doctors': [
        for (final id in (body['doctorIds'] as List? ?? const []))
          if (_findBy(doctors, id as String) case final doctor?)
            {
              'id': doctor['id'],
              'firstName': doctor['firstName'],
              'lastName': doctor['lastName'],
            },
      ],
      'createdAtUtc': DateTime.now().toUtc().toIso8601String(),
      'updatedAtUtc': DateTime.now().toUtc().toIso8601String(),
    };
    services.add(item);
    return jsonResponse(item, statusCode: 201);
  }

  List<Map<String, dynamic>> _slotsForDate(
    String doctorId,
    String serviceId,
    String date,
  ) {
    final service = _findBy(services, serviceId);
    if (service == null) {
      return const [];
    }
    final duration = service['durationMinutes'] as int;
    final slots = <Map<String, dynamic>>[];
    for (final time in const ['09:00', '10:30', '14:00', '15:30']) {
      final start = ClinicTime.toUtc(date, time, timeZoneId);
      if (start.isBefore(DateTime.now().toUtc())) {
        continue;
      }
      final end = start.add(Duration(minutes: duration));
      final taken = bookings.any((booking) {
        final active =
            booking['status'] == 'Pending' || booking['status'] == 'Confirmed';
        if (!active || booking['doctorId'] != doctorId) {
          return false;
        }
        final bookingStart = DateTime.parse(
          booking['startDateTimeUtc'] as String,
        );
        final bookingEnd = DateTime.parse(booking['endDateTimeUtc'] as String);
        return bookingStart.isBefore(end) && bookingEnd.isAfter(start);
      });
      if (taken) {
        continue;
      }
      final local = ClinicTime.fromUtc(start, timeZoneId);
      final localEnd = ClinicTime.fromUtc(end, timeZoneId);
      slots.add({
        'startDateTimeUtc': start.toIso8601String(),
        'endDateTimeUtc': end.toIso8601String(),
        'localDate': ClinicTime.dateKey(local),
        'localStartTime': '${ClinicTime.time(local)}:00',
        'localEndTime': '${ClinicTime.time(localEnd)}:00',
        'durationMinutes': duration,
      });
    }
    return slots;
  }

  String firstAvailableDate() {
    final now = ClinicTime.now(timeZoneId);
    for (var index = 0; index < 14; index++) {
      final date = ClinicTime.dateKey(
        ClinicTime.atLocalDate(
          ClinicTime.dateKey(now.add(Duration(days: index))),
          timeZoneId,
        ),
      );
      if (_slotsForDate('doc-1', 'svc-1', date).isNotEmpty) {
        return date;
      }
    }
    return ClinicTime.dateKey(now);
  }

  ResponseBody _availabilityDates(Map<String, dynamic> query) {
    final doctorId = query['doctorId'] as String? ?? '';
    final serviceId = query['serviceId'] as String? ?? '';
    final from = query['from'] as String? ?? '';
    final to = query['to'] as String? ?? '';
    if (_findBy(doctors, doctorId) == null) {
      return _problem(404, 'doctor_not_found', 'Doctor not found.');
    }
    if (_findBy(services, serviceId) == null) {
      return _problem(404, 'service_not_found', 'Service not found.');
    }
    final start = DateTime.parse('${from}T00:00:00Z');
    final end = DateTime.parse('${to}T00:00:00Z');
    final dates = <Map<String, dynamic>>[];
    for (
      var day = start;
      !day.isAfter(end);
      day = day.add(const Duration(days: 1))
    ) {
      final date = day.toIso8601String().substring(0, 10);
      final count = _slotsForDate(doctorId, serviceId, date).length;
      if (count > 0) {
        dates.add({'date': date, 'availableSlotCount': count});
      }
    }
    return jsonResponse({
      'doctorId': doctorId,
      'serviceId': serviceId,
      'from': from,
      'to': to,
      'timeZoneId': timeZoneId,
      'dates': dates,
    });
  }

  ResponseBody _availabilitySlots(Map<String, dynamic> query) {
    final doctorId = query['doctorId'] as String? ?? '';
    final serviceId = query['serviceId'] as String? ?? '';
    final date = query['date'] as String? ?? '';
    if (_findBy(doctors, doctorId) == null) {
      return _problem(404, 'doctor_not_found', 'Doctor not found.');
    }
    final service = _findBy(services, serviceId);
    if (service == null) {
      return _problem(404, 'service_not_found', 'Service not found.');
    }
    return jsonResponse({
      'doctorId': doctorId,
      'serviceId': serviceId,
      'date': date,
      'timeZoneId': timeZoneId,
      'durationMinutes': service['durationMinutes'],
      'slots': _slotsForDate(doctorId, serviceId, date),
    });
  }

  ResponseBody _bookingsList(String path, Map<String, dynamic> query) {
    var items = [...bookings];
    final now = DateTime.now().toUtc();
    final scope = path.split('/').last;
    if (scope == 'upcoming') {
      items =
          items
              .where(
                (booking) =>
                    booking['status'] == 'Pending' ||
                    booking['status'] == 'Confirmed',
              )
              .where(
                (booking) =>
                    !DateTime.parse(booking['startDateTimeUtc'] as String)
                        .toUtc()
                        .isBefore(now),
              )
              .toList()
            ..sort(
              (a, b) => DateTime.parse(a['startDateTimeUtc'] as String)
                  .compareTo(DateTime.parse(b['startDateTimeUtc'] as String)),
            );
    } else if (scope == 'past' || scope == 'history') {
      items =
          items
              .where(
                (booking) =>
                    DateTime.parse(booking['startDateTimeUtc'] as String)
                        .toUtc()
                        .isBefore(now),
              )
              .toList()
            ..sort(
              (a, b) => DateTime.parse(b['startDateTimeUtc'] as String)
                  .compareTo(DateTime.parse(a['startDateTimeUtc'] as String)),
            );
    } else {
      items.sort(
        (a, b) =>
            DateTime.parse(b['startDateTimeUtc'] as String)
                .compareTo(DateTime.parse(a['startDateTimeUtc'] as String)),
      );
    }
    final status = query['status'];
    if (status != null) {
      items = items
          .where(
            (booking) =>
                '${booking['status']}'.toLowerCase() == '$status'.toLowerCase(),
          )
          .toList();
    }
    return _paged(items, _optionsWithQuery(query));
  }

  ResponseBody _createBooking(RequestOptions options) {
    final body = _body(options);
    final key = options.headers['Idempotency-Key']?.toString();
    if (key == null || key.isEmpty) {
      return problemResponse(
        status: 400,
        code: 'validation_failed',
        detail: 'The idempotency key is required.',
      );
    }
    final payload = jsonEncode({
      'doctorId': body['doctorId'],
      'serviceId': body['serviceId'],
      'startDateTimeUtc': body['startDateTimeUtc'],
      'notes': body['notes'],
    });
    final existing = _idempotency[key];
    if (existing != null) {
      if (existing['payload'] != payload) {
        return _problem(
          409,
          'idempotency_key_reused',
          'This idempotency key was used with different booking details.',
        );
      }
      return jsonResponse(existing['booking'], statusCode: 201);
    }
    if (failNextBookingCreate) {
      failNextBookingCreate = false;
      return _problem(503, 'server_error', 'The server had a problem.');
    }
    final doctor = _findBy(doctors, body['doctorId'] as String);
    final service = _findBy(services, body['serviceId'] as String);
    if (doctor == null) {
      return _problem(404, 'doctor_not_found', 'Doctor not found.');
    }
    if (service == null) {
      return _problem(404, 'service_not_found', 'Service not found.');
    }
    final start = DateTime.parse(body['startDateTimeUtc'] as String).toUtc();
    final end = start.add(Duration(minutes: service['durationMinutes'] as int));
    final overlaps = bookings.where((booking) {
      final active =
          booking['status'] == 'Pending' || booking['status'] == 'Confirmed';
      if (!active || booking['doctorId'] != doctor['id']) {
        return false;
      }
      final bookingStart = DateTime.parse(
        booking['startDateTimeUtc'] as String,
      );
      final bookingEnd = DateTime.parse(booking['endDateTimeUtc'] as String);
      return bookingStart.isBefore(end) && bookingEnd.isAfter(start);
    }).isNotEmpty;
    if (overlaps) {
      return _problem(
        409,
        'slot_unavailable',
        'That time is no longer available.',
      );
    }
    final now = DateTime.now().toUtc();
    final booking = {
      'id': 'booking-${++_sequence}',
      'customerId': 'cust-1',
      'doctorId': doctor['id'],
      'serviceId': service['id'],
      'startDateTimeUtc': start.toIso8601String(),
      'endDateTimeUtc': end.toIso8601String(),
      'status': 'Pending',
      'notes': body['notes'],
      'priceAtBooking': service['price'],
      'doctorCapacityUnit': 1,
      'pendingExpiresAtUtc': now
          .add(const Duration(hours: 24))
          .toIso8601String(),
      'cancellationReason': null,
      'cancelledAtUtc': null,
      'createdAtUtc': now.toIso8601String(),
      'updatedAtUtc': now.toIso8601String(),
      'resources': <Map<String, dynamic>>[],
    };
    bookings.add(booking);
    _idempotency[key] = {'payload': payload, 'booking': booking};
    return jsonResponse(booking, statusCode: 201);
  }

  ResponseBody _bookingAction(
    String id,
    String action,
    Map<String, dynamic> body,
  ) {
    final booking = _findBy(bookings, id);
    if (booking == null) {
      return _problem(404, 'booking_not_found', 'Booking not found.');
    }
    switch (action) {
      case 'confirm':
        booking['status'] = 'Confirmed';
        break;
      case 'complete':
        booking['status'] = 'Completed';
        break;
      case 'no-show':
        booking['status'] = 'NoShow';
        break;
      case 'cancel':
        booking['status'] = 'Cancelled';
        booking['cancellationReason'] = body['reason'] ?? 'PatientRequest';
        booking['cancelledAtUtc'] = DateTime.now().toUtc().toIso8601String();
        break;
    }
    booking['updatedAtUtc'] = DateTime.now().toUtc().toIso8601String();
    return jsonResponse(booking);
  }
}
