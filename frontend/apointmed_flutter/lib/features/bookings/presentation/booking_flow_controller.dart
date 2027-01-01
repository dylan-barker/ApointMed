import 'dart:math';

import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../../../core/errors/api_exception.dart';
import '../../availability/data/availability_providers.dart';
import '../../availability/domain/availability_models.dart';
import '../../doctors/domain/doctor.dart';
import '../data/booking_providers.dart';
import '../domain/booking.dart';

class BookingFlowState {
  const BookingFlowState({
    this.doctor,
    this.service,
    this.date,
    this.slot,
    this.notes = '',
    this.step = 1,
    this.isSubmitting = false,
    this.error,
    this.conflict = false,
    this.idempotencyKey,
    this.receipt,
  });

  final Doctor? doctor;
  final DoctorServiceOption? service;
  final String? date;
  final AvailableSlot? slot;
  final String notes;
  final int step;
  final bool isSubmitting;
  final String? error;
  final bool conflict;
  final String? idempotencyKey;
  final Booking? receipt;

  BookingFlowState copyWith({
    Doctor? doctor,
    DoctorServiceOption? service,
    String? date,
    AvailableSlot? slot,
    String? notes,
    int? step,
    bool? isSubmitting,
    String? error,
    bool? conflict,
    String? idempotencyKey,
    Booking? receipt,
    bool clearDoctor = false,
    bool clearService = false,
    bool clearDate = false,
    bool clearSlot = false,
    bool clearError = false,
    bool clearKey = false,
  }) {
    return BookingFlowState(
      doctor: clearDoctor ? null : doctor ?? this.doctor,
      service: clearService ? null : service ?? this.service,
      date: clearDate ? null : date ?? this.date,
      slot: clearSlot ? null : slot ?? this.slot,
      notes: notes ?? this.notes,
      step: step ?? this.step,
      isSubmitting: isSubmitting ?? this.isSubmitting,
      error: clearError ? null : error ?? this.error,
      conflict: conflict ?? this.conflict,
      idempotencyKey: clearKey ? null : idempotencyKey ?? this.idempotencyKey,
      receipt: receipt ?? this.receipt,
    );
  }
}

final bookingFlowProvider =
    NotifierProvider.autoDispose<BookingFlowController, BookingFlowState>(
      BookingFlowController.new,
    );

class BookingFlowController extends Notifier<BookingFlowState> {
  @override
  BookingFlowState build() => const BookingFlowState();

  void selectDoctor(Doctor doctor) {
    state = BookingFlowState(doctor: doctor, notes: state.notes, step: 2);
  }

  void selectService(DoctorServiceOption service) {
    state = state.copyWith(
      service: service,
      clearDate: true,
      clearSlot: true,
      clearError: true,
      clearKey: true,
      step: 3,
    );
  }

  void selectDate(String date) {
    state = state.copyWith(
      date: date,
      clearSlot: true,
      clearError: true,
      clearKey: true,
      step: 4,
    );
  }

  void selectSlot(AvailableSlot slot) {
    state = state.copyWith(
      slot: slot,
      clearError: true,
      clearKey: true,
      step: 5,
    );
  }

  void setNotes(String notes) {
    state = state.copyWith(notes: notes, clearKey: true);
  }

  void goToStep(int step) {
    state = state.copyWith(step: step, clearError: true, conflict: false);
  }

  void goBack() {
    if (state.step <= 1) {
      return;
    }
    state = state.copyWith(
      step: state.step - 1,
      clearError: true,
      conflict: false,
    );
  }

  void reset() => state = const BookingFlowState();

  Future<void> submit() async {
    final current = state;
    final doctor = current.doctor;
    final service = current.service;
    final date = current.date;
    final slot = current.slot;
    if (doctor == null ||
        service == null ||
        date == null ||
        slot == null ||
        current.isSubmitting) {
      return;
    }

    state = current.copyWith(
      isSubmitting: true,
      clearError: true,
      conflict: false,
    );
    final query = SlotQuery(
      doctorId: doctor.id,
      serviceId: service.id,
      date: date,
    );
    try {
      ref.invalidate(availabilitySlotsProvider(query));
      final fresh = await ref.read(availabilitySlotsProvider(query).future);
      final stillAvailable = fresh.slots.any(
        (candidate) => candidate.startDateTimeUtc == slot.startDateTimeUtc,
      );
      if (!stillAvailable) {
        ref.invalidate(availabilityDatesProvider);
        state = state.copyWith(
          isSubmitting: false,
          clearSlot: true,
          clearKey: true,
          step: 4,
          conflict: true,
          error: 'That time was just booked. Choose another.',
        );
        return;
      }

      final key = state.idempotencyKey ?? _newIdempotencyKey();
      state = state.copyWith(idempotencyKey: key);
      final booking = await ref
          .read(bookingRepositoryProvider)
          .create(
            doctorId: doctor.id,
            serviceId: service.id,
            startDateTimeUtc: slot.startDateTimeUtc,
            idempotencyKey: key,
            notes: state.notes,
          );
      ref.invalidate(patientUpcomingBookingsProvider);
      ref.invalidate(patientPastBookingsProvider);
      ref.invalidate(patientHistoryBookingsProvider);
      ref.invalidate(doctorTodayScheduleProvider);
      ref.invalidate(adminBookingsProvider);
      ref.invalidate(availabilityDatesProvider);
      ref.invalidate(availabilitySlotsProvider);
      state = BookingFlowState(
        doctor: doctor,
        service: service,
        date: date,
        slot: slot,
        notes: state.notes,
        step: 6,
        receipt: booking,
      );
    } on ApiException catch (error) {
      final isConflict = error.isConflict;
      if (isConflict) {
        ref.invalidate(availabilityDatesProvider);
        ref.invalidate(availabilitySlotsProvider(query));
      }
      state = state.copyWith(
        isSubmitting: false,
        conflict: isConflict,
        error: isConflict ? _conflictMessage(error) : error.message,
        step: isConflict ? 4 : state.step,
        clearSlot: isConflict,
        clearKey: isConflict,
      );
    } catch (_) {
      state = state.copyWith(
        isSubmitting: false,
        error: 'Something went wrong. Try again.',
      );
    }
  }

  String _conflictMessage(ApiException error) {
    return switch (error.code) {
      'slot_unavailable' ||
      'patient_booking_overlap' ||
      'doctor_unavailable' ||
      'service_unavailable' => 'That time was just booked. Choose another.',
      'idempotency_key_reused' =>
        'That request changed while sending. Check the details and try again.',
      _ => error.message,
    };
  }

  String _newIdempotencyKey() {
    final random = Random.secure();
    final suffix = random.nextInt(1 << 31).toRadixString(16);
    return '${DateTime.now().microsecondsSinceEpoch}-$suffix';
  }
}
