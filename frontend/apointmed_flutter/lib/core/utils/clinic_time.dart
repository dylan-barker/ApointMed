import 'package:timezone/data/latest.dart' as tzdata;
import 'package:timezone/timezone.dart' as tz;

/// Converts UTC API instants to the clinic's configured IANA time zone.
abstract final class ClinicTime {
  static bool _initialized = false;

  static void ensureInitialized() {
    if (!_initialized) {
      tzdata.initializeTimeZones();
      _initialized = true;
    }
  }

  static tz.Location _location(String timeZoneId) {
    ensureInitialized();
    return tz.getLocation(timeZoneId);
  }

  static tz.TZDateTime fromUtc(DateTime utc, String timeZoneId) {
    return tz.TZDateTime.from(utc.toUtc(), _location(timeZoneId));
  }

  static tz.TZDateTime now(String timeZoneId) {
    return tz.TZDateTime.now(_location(timeZoneId));
  }

  /// Midnight of the clinic-local date for a `YYYY-MM-DD` API value.
  static tz.TZDateTime atLocalDate(String date, String timeZoneId) {
    final parts = date.split('-').map(int.parse).toList();
    return tz.TZDateTime(_location(timeZoneId), parts[0], parts[1], parts[2]);
  }

  /// Converts a clinic-local date and `HH:mm[:ss]` time to a UTC instant.
  static DateTime toUtc(String date, String time, String timeZoneId) {
    final dateParts = date.split('-').map(int.parse).toList();
    final timeParts = time.split(':').map(int.parse).toList();
    return tz.TZDateTime(
      _location(timeZoneId),
      dateParts[0],
      dateParts[1],
      dateParts[2],
      timeParts[0],
      timeParts.length > 1 ? timeParts[1] : 0,
    ).toUtc();
  }

  static String dateKey(DateTime local) {
    final y = local.year.toString().padLeft(4, '0');
    final m = local.month.toString().padLeft(2, '0');
    final d = local.day.toString().padLeft(2, '0');
    return '$y-$m-$d';
  }

  static String time(DateTime local) {
    final h = local.hour.toString().padLeft(2, '0');
    final m = local.minute.toString().padLeft(2, '0');
    return '$h:$m';
  }

  static String date(DateTime local) {
    return '${_weekdayShort[local.weekday]} ${local.day} '
        '${_monthShort[local.month - 1]} ${local.year}';
  }

  static String longDate(DateTime local) {
    return '${_weekdayLong[local.weekday]} ${local.day} '
        '${_monthLong[local.month - 1]} ${local.year}';
  }

  static String dateTime(DateTime local) {
    return '${date(local)}, ${time(local)}';
  }

  static String timeZoneName(String timeZoneId) {
    final city = timeZoneId.split('/').last.replaceAll('_', ' ');
    return 'Clinic time ($city)';
  }

  const ClinicTime._();

  static const _weekdayShort = [
    '',
    'Mon',
    'Tue',
    'Wed',
    'Thu',
    'Fri',
    'Sat',
    'Sun',
  ];
  static const _weekdayLong = [
    '',
    'Monday',
    'Tuesday',
    'Wednesday',
    'Thursday',
    'Friday',
    'Saturday',
    'Sunday',
  ];
  static const _monthShort = [
    'Jan',
    'Feb',
    'Mar',
    'Apr',
    'May',
    'Jun',
    'Jul',
    'Aug',
    'Sep',
    'Oct',
    'Nov',
    'Dec',
  ];
  static const _monthLong = [
    'January',
    'February',
    'March',
    'April',
    'May',
    'June',
    'July',
    'August',
    'September',
    'October',
    'November',
    'December',
  ];
}
