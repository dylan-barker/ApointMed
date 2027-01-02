AppointMed/
│
├── frontend/
│   └── appointmed_flutter/
│       ├── android/
│       ├── ios/
│       ├── web/
│       ├── assets/
│       │
│       ├── lib/
│       │   ├── app/
│       │   │   ├── router/
│       │   │   ├── theme/
│       │   │   └── config/
│       │   │
│       │   ├── core/
│       │   │   ├── constants/
│       │   │   ├── errors/
│       │   │   ├── network/
│       │   │   ├── storage/
│       │   │   ├── utils/
│       │   │   └── widgets/
│       │   │
│       │   ├── features/
│       │   │   ├── authentication/
│       │   │   │   ├── data/
│       │   │   │   ├── domain/
│       │   │   │   └── presentation/
│       │   │   │
│       │   │   ├── bookings/
│       │   │   ├── availability/
│       │   │   ├── customers/
│       │   │   ├── doctors/
│       │   │   ├── services/
│       │   │   └── administration/
│       │   │
│       │   └── main.dart
│       │
│       ├── test/
│       ├── pubspec.yaml
│       └── analysis_options.yaml
│
├── backend/
│   └── AppointMed.Api/
│       ├── Features/
│       │   ├── Authentication/
│       │   │   ├── Login/
│       │   │   ├── Register/
│       │   │   ├── RefreshToken/
│       │   │   ├── Logout/
│       │   │   ├── ForgotPassword/
│       │   │   └── ResetPassword/
│       │   │
│       │   ├── Bookings/
│       │   │   ├── CreateBooking/
│       │   │   ├── UpdateBooking/
│       │   │   ├── CancelBooking/
│       │   │   ├── ConfirmBooking/
│       │   │   ├── CompleteBooking/
│       │   │   ├── MarkNoShow/
│       │   │   ├── ExpirePendingBookings/
│       │   │   ├── GetBookingById/
│       │   │   ├── GetBookingHistory/
│       │   │   └── GetBookings/
│       │   │
│       │   ├── Availability/
│       │   │   ├── GetAvailableSlots/
│       │   │   ├── GetAvailableDates/
│       │   │   ├── ManageScheduleExceptions/
│       │   │   ├── ManageWorkingHours/
│       │   │   ├── ManageHolidays/
│       │   │   ├── ManageBlockedPeriods/
│       │   │   └── ManageCapacity/
│       │   │
│       │   ├── Customers/
│       │   ├── Doctors/
│       │   ├── Services/
│       │   ├── Resources/
│       │   ├── Administration/
│       │   └── Reports/
│       │
│       ├── Common/
│       │   ├── Behaviors/
│       │   ├── Exceptions/
│       │   ├── Authorization/
│       │   ├── Pagination/
│       │   ├── Results/
│       │   └── Middleware/
│       │
│       ├── Domain/
│       │   ├── Entities/
│       │   └── Enums/
│       │
│       ├── Infrastructure/
│       │   ├── Persistence/
│       │   │   ├── Configurations/
│       │   │   ├── Migrations/
│       │   │   ├── Seed/
│       │   │   └── AppDbContext.cs
│       │   │
│       │   ├── Identity/
│       │   ├── Authentication/
│       │   ├── Notifications/
│       │   └── Services/
│       │
│       ├── Properties/
│       ├── Program.cs
│       ├── appsettings.json
│       ├── appsettings.Development.json
│       └── AppointMed.Api.csproj
│
├── tests/
│   └── AppointMed.Tests/
│       ├── Unit/
│       ├── Integration/
│       ├── Architecture/
│       └── AppointMed.Tests.csproj
│
├── docs/
│   ├── architecture/
│   ├── api-documentation/
│   ├── database/
│   └── requirements/
│
├── docker/
│   └── postgres/
│
├── docker-compose.yml
├── .gitignore
├── README.md
└── AppointMed.sln
