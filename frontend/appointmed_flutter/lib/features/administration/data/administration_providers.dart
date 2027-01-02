import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../../authentication/data/authentication_providers.dart';
import '../domain/administration_models.dart';
import 'administration_repository.dart';

final administrationRepositoryProvider = Provider<AdministrationRepository>((
  ref,
) {
  return AdministrationRepository(ref.watch(authorizedApiClientProvider));
});

final adminUsersProvider = FutureProvider<List<AdminUser>>((ref) {
  return ref.watch(administrationRepositoryProvider).listUsers();
});

final adminRolesProvider = FutureProvider<List<AdminRole>>((ref) {
  return ref.watch(administrationRepositoryProvider).listRoles();
});

final adminPermissionsProvider = FutureProvider<List<AdminPermission>>((ref) {
  return ref.watch(administrationRepositoryProvider).listPermissions();
});

final bookingPolicyProvider = FutureProvider<BookingPolicy>((ref) {
  return ref.watch(administrationRepositoryProvider).getBookingPolicy();
});

final holidaysProvider = FutureProvider<List<ClinicHoliday>>((ref) {
  return ref.watch(administrationRepositoryProvider).listHolidays();
});

final blockedPeriodsProvider =
    FutureProvider.family<List<DoctorBlockedPeriod>, String>((ref, doctorId) {
      return ref
          .watch(administrationRepositoryProvider)
          .listBlockedPeriods(doctorId, isActive: true);
    });

final scheduleExceptionsProvider =
    FutureProvider.family<List<DoctorScheduleException>, String>((
      ref,
      doctorId,
    ) {
      return ref
          .watch(administrationRepositoryProvider)
          .listScheduleExceptions(doctorId);
    });

typedef AdminReportRange = ({String from, String to});

final adminReportProvider =
    FutureProvider.family<AdminReport, AdminReportRange>((ref, range) {
      return ref
          .watch(administrationRepositoryProvider)
          .getReport(from: range.from, to: range.to);
    });
