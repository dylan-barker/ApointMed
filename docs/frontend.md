Project: ApointMed – Doctor Appointment Booking Application (Flutter)

Act as a Senior Flutter Architect and Senior Flutter Developer.

I want you to build a professional, production-ready doctor appointment booking application called ApointMed.

The frontend must be developed using Flutter and Dart, following a Feature-First (Feature-Based) Architecture.

The application must be scalable, maintainable, testable, and follow Flutter best practices.

1. Architecture and project structure

Use Feature-First Architecture.

Organize the application by business features rather than technical layers alone.

Each feature should contain its own relevant components, such as:

data
domain
presentation

Follow architecture.md for the overall repository layout. Suggested lib/ structure:

text
lib/
├── app/
│   ├── app.dart
│   ├── router/
│   ├── theme/
│   └── config/
│
├── core/
│   ├── constants/
│   ├── errors/
│   ├── network/
│   ├── storage/
│   ├── utils/
│   ├── widgets/
│   └── services/
│
├── features/
│   ├── authentication/
│   │   ├── data/
│   │   ├── domain/
│   │   └── presentation/
│   │
│   ├── bookings/
│   │   ├── data/
│   │   ├── domain/
│   │   └── presentation/
│   │
│   ├── availability/
│   │   ├── data/
│   │   ├── domain/
│   │   └── presentation/
│   │
│   ├── customers/
│   │   ├── data/
│   │   ├── domain/
│   │   └── presentation/
│   │
│   ├── doctors/
│   │   ├── data/
│   │   ├── domain/
│   │   └── presentation/
│   │
│   ├── services/
│   │   ├── data/
│   │   ├── domain/
│   │   └── presentation/
│   │
│   └── administration/
│       ├── data/
│       ├── domain/
│       └── presentation/
│
└── main.dart


Keep features independent and avoid unnecessary coupling.

2. Technology stack

Use the following technologies:

Flutter (latest stable version).
Dart.
Riverpod for state management and dependency injection.
GoRouter for navigation and routing.
Dio for HTTP communication.
Freezed for immutable models and union types.
Json Serializable for JSON serialization.
Flutter Secure Storage for securely storing authentication tokens.
Shared Preferences where appropriate for non-sensitive local settings.

Use repository patterns and clearly separate presentation, business logic, and data access.

3. Application features
A. Authentication

Implement:

User login.
User registration.
Logout.
Forgot password.
Reset password.
Privacy consent at registration.
Access token management.
Refresh token handling.
Role-based navigation.
Authentication state management.

Support different user roles:

Patient.
Doctor.
Administrator.
B. Booking management

This is the core feature of ApointMed.

Implement:

Submit appointment requests (created as Pending).
Update appointments.
Cancel appointments.
Confirm, complete and mark no-show (doctor and administrator only).
View upcoming appointments.
View past appointments.
View booking history.
Display appointment status.
Appointment details.
Filter appointments by date and status.

Booking statuses should include:

Pending.
Confirmed.
Cancelled.
Completed.
NoShow.

The UI must clearly communicate the current appointment status.

C. Availability management

Implement:

View available doctors.
View available appointment dates.
View available time slots.
Display doctor working hours.
Display unavailable dates.
Display holidays.
Display blocked periods.
Display available booking capacity.

Patients must only be able to select available time slots.

Refresh availability from the backend before submitting a booking.

Never assume that a previously displayed slot is still available.

D. Customer management

Implement:

Patient profiles.
View profile information.
Update personal information.
Contact information.
View appointment history.
Manage personal details.
E. Doctor management

Implement:

Doctor profiles.
Doctor specialties.
Doctor contact information.
Doctor availability.
Doctor appointment schedules.
Doctor appointment history.
F. Administration

Provide administrative screens for:

Managing doctors and resources.
Managing services.
Managing working hours.
Managing holidays.
Managing blocked periods.
Configuring booking policies.
Viewing bookings.
Managing users.
Managing roles and permissions.
Viewing reports and analytics.

Only display administrative features to authorized users.

4. UI/UX requirements

Create a modern, professional healthcare application.

The visual design should communicate trust, simplicity, and professionalism.

Use:

Clean and minimal layouts.
Consistent spacing.
Reusable widgets.
Responsive layouts.
Professional typography.
A consistent color palette.
Light and dark themes.
Accessible components.
Loading indicators.
Empty states.
Error states.
Confirmation dialogs.
Form validation.

Create reusable components such as:

Appointment cards.
Doctor cards.
Date selectors.
Time slot selectors.
Status badges.
Input fields.
Primary and secondary buttons.
Loading widgets.
Error widgets.

The booking experience should be simple:

Select a doctor.
Select a service.
Select an available date.
Select an available time slot.
Review appointment details.
Submit the booking request.
Display the request receipt with Pending status, and explain that the clinic will confirm it.
5. API integration

The Flutter application must communicate with an ASP.NET Core Web API.

Use Dio for API communication.

Create a centralized API client with:

Base URL configuration.
Authentication interceptors.
Access token handling.
Refresh token handling.
Request and response logging in development.
Standardized error handling.
Network error handling.
Request cancellation where appropriate.

Use strongly typed request and response models.

Do not put API calls directly inside UI widgets.

Use repositories to communicate with the backend.

Keep the API endpoints configurable through environment configuration.

6. State management

Use Riverpod consistently.

Requirements:

Use providers for dependency injection.
Use AsyncNotifier or Notifier where appropriate.
Keep business logic outside widgets.
Handle loading, success, and error states.
Avoid unnecessary rebuilds.
Keep state management feature-specific.
7. Security

Implement:

Secure token storage on Android and iOS.
On web, keep the access token in memory and use an HttpOnly refresh cookie.
Support mobile and tablet (Android and iOS) and desktop (web browser) from the first release, following the responsive layouts in design.md.
Role-based UI access.
Input validation.
Safe handling of authentication failures.
No hardcoded credentials or secrets.
No sensitive patient information in application logs.

Remember that backend authorization is the actual security boundary. Hiding a screen in Flutter does not replace server-side authorization.

8. Booking and double-booking prevention

Double-booking prevention must be enforced by the backend.

The Flutter frontend should:

Display only available slots returned by the backend.
Refresh availability before booking.
Handle booking conflicts gracefully.
Display a friendly message when a slot has already been booked.
Allow the patient to select another available slot.
Prevent duplicate submissions while a booking request is processing.
Send an Idempotency-Key with each booking request and reuse it when retrying the same request.
Show expired Pending requests clearly (Cancelled, reason Expired).

Do not rely on frontend validation to prevent double bookings.

9. Testing

Implement:

Unit tests for business logic.
Repository tests.
Widget tests.
Provider tests.
Integration tests for important booking flows.

Pay special attention to booking creation, cancellation, and booking conflict handling.

10. Development instructions

Build the application incrementally.

Follow these principles:

Clean Architecture principles within each feature.
SOLID principles.
DRY.
Separation of concerns.
Reusable components.
Strong typing.
Meaningful naming conventions.
Consistent error handling.
Production-quality code.

Do not create one massive file containing the entire application.

Do not mix business logic with UI code.

Do not introduce unnecessary abstractions or packages.

Before implementing a feature, explain the architecture and files that will be created.

Generate complete, working code rather than pseudocode.

Final objective

Build ApointMed as a professional, scalable Flutter healthcare appointment booking application that integrates cleanly with an ASP.NET Core backend.