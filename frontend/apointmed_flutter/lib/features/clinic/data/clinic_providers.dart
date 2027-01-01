import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../../../core/network/json_utils.dart';
import '../../authentication/data/authentication_providers.dart';

final clinicTimeZoneProvider = FutureProvider<String>((ref) async {
  final data = await ref
      .watch(authorizedApiClientProvider)
      .get<Map<String, dynamic>>('/api/clinic/time-zone', decoder: decodeMap);
  return data['timeZoneId'] as String? ?? 'Africa/Johannesburg';
});
