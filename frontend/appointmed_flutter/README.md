# AppointMed Flutter app

Flutter client for AppointMed. Phase 7 provides the design system foundation,
authentication, secure session storage, role-based routing and responsive shell.

## Requirements

- Flutter 3.47 or newer (Dart 3.13)
- A running AppointMed API, by default at `http://localhost:5080`

## Setup

```sh
flutter pub get
dart run build_runner build
```

Generated Freezed and JSON files are committed, so `build_runner` is only needed
after changing files in `lib/**/data/models/`.

## Run

Development defaults to `APP_ENV=dev` and `API_BASE_URL=http://localhost:5080`.

```sh
flutter run
```

Staging and production builds require an explicit API URL, for example:

```sh
flutter run --dart-define=APP_ENV=staging --dart-define=API_BASE_URL=https://api.staging.example
```

## Tests and checks

```sh
dart format --output=none --set-exit-if-changed .
flutter analyze
flutter test
```

## Password reset deep links

The API sends reset links in the form
`appointmed://reset-password?email=...&token=...`.

- Android: `android/app/src/main/AndroidManifest.xml` registers the `appointmed`
  scheme with host `reset-password`.
- iOS: `ios/Runner/Info.plist` registers the `appointmed` URL scheme.

Flutter's built-in deep linking is disabled so links are handled only by the
app's deep link service, which maps a reset link to `/reset-password`.
