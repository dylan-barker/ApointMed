import 'dart:async';

import 'package:appointmed_flutter/core/errors/api_exception.dart';
import 'package:appointmed_flutter/features/authentication/data/authentication_providers.dart';
import 'package:appointmed_flutter/features/authentication/domain/app_role.dart';
import 'package:appointmed_flutter/features/authentication/presentation/auth_controller.dart';
import 'package:appointmed_flutter/features/authentication/presentation/auth_state.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:flutter_test/flutter_test.dart';

import '../../support/fake_auth_repository.dart';

ProviderContainer _container({
  required FakeAuthRepository repository,
  Stream<void>? expired,
}) {
  final container = ProviderContainer(
    overrides: [
      authRepositoryProvider.overrideWithValue(repository),
      sessionExpiredStreamProvider.overrideWithValue(
        expired ?? const Stream<void>.empty(),
      ),
    ],
  );
  addTearDown(container.dispose);
  // Keep the provider alive for the whole test.
  container.listen(authControllerProvider, (_, _) {});
  return container;
}

void main() {
  test('build restores a signed-in user', () async {
    final repository = FakeAuthRepository(
      restoredUser: testUser(
        email: 'patient@example.com',
        roles: {AppRole.patient},
      ),
    );
    final container = _container(repository: repository);

    final state = await container.read(authControllerProvider.future);

    expect(state.status, AuthStatus.authenticated);
    expect(state.user?.email, 'patient@example.com');
    expect(repository.restoreCalls, 1);
  });

  test('build reports unauthenticated when there is no session', () async {
    final container = _container(repository: FakeAuthRepository());

    final state = await container.read(authControllerProvider.future);

    expect(state.isUnauthenticated, isTrue);
    expect(state.user, isNull);
  });

  test('build reports a retryable failure on network errors', () async {
    final repository = FakeAuthRepository(
      restoreError: const ApiException(
        kind: ApiErrorKind.network,
        code: 'network_unavailable',
        message: "We couldn't reach the server.",
      ),
    );
    final container = _container(repository: repository);

    final state = await container.read(authControllerProvider.future);

    expect(state.hasFailure, isTrue);
    expect(state.message, "We couldn't reach the server.");
  });

  test('retryBootstrap re-runs restoreSession', () async {
    final repository = FakeAuthRepository(
      restoreError: const ApiException(
        kind: ApiErrorKind.network,
        code: 'network_unavailable',
        message: 'Offline',
      ),
    );
    final container = _container(repository: repository);
    await container.read(authControllerProvider.future);

    repository.restoreError = null;
    repository.restoredUser = testUser(email: 'doctor@example.com');
    await container.read(authControllerProvider.notifier).retryBootstrap();

    final state = container.read(authControllerProvider).requireValue;
    expect(state.status, AuthStatus.authenticated);
    expect(state.user?.email, 'doctor@example.com');
    expect(repository.restoreCalls, 2);
  });

  test('session expiry stream signs the user out', () async {
    final controller = StreamController<void>.broadcast();
    addTearDown(controller.close);
    final repository = FakeAuthRepository(restoredUser: testUser());
    final container = _container(
      repository: repository,
      expired: controller.stream,
    );
    await container.read(authControllerProvider.future);

    controller.add(null);
    await Future<void>.delayed(Duration.zero);

    final state = container.read(authControllerProvider).requireValue;
    expect(state.isUnauthenticated, isTrue);
  });

  test('login stores the returned user and notifies listeners', () async {
    final repository = FakeAuthRepository(
      loginUser: testUser(email: 'doctor@example.com', roles: {AppRole.doctor}),
    );
    final container = _container(repository: repository);
    await container.read(authControllerProvider.future);
    var notifications = 0;
    container.listen(authControllerProvider, (_, _) => notifications++);

    await container
        .read(authControllerProvider.notifier)
        .login(email: ' doctor@example.com ', password: 'Password123!');

    final state = container.read(authControllerProvider).requireValue;
    expect(state.status, AuthStatus.authenticated);
    expect(state.user?.primaryRole, AppRole.doctor);
    expect(repository.lastLoginEmail, ' doctor@example.com ');
    expect(repository.lastLoginPassword, 'Password123!');
    expect(notifications, greaterThan(0));
  });

  test(
    'login failure keeps state unchanged and rethrows ApiException',
    () async {
      final repository = FakeAuthRepository(
        loginError: const ApiException(
          kind: ApiErrorKind.unauthorized,
          code: 'invalid_credentials',
          message: 'The email or password is incorrect.',
        ),
      );
      final container = _container(repository: repository);
      await container.read(authControllerProvider.future);

      await expectLater(
        container
            .read(authControllerProvider.notifier)
            .login(email: 'patient@example.com', password: 'bad'),
        throwsA(isA<ApiException>()),
      );

      final state = container.read(authControllerProvider).requireValue;
      expect(state.isUnauthenticated, isTrue);
    },
  );

  test('register signs the new user in', () async {
    final repository = FakeAuthRepository(
      registerUser: testUser(
        email: 'new@example.com',
        firstName: 'Nina',
        lastName: 'New',
      ),
    );
    final container = _container(repository: repository);
    await container.read(authControllerProvider.future);

    await container
        .read(authControllerProvider.notifier)
        .register(
          firstName: 'Nina',
          lastName: 'New',
          email: 'new@example.com',
          password: 'Password123!',
          privacyConsent: true,
        );

    final state = container.read(authControllerProvider).requireValue;
    expect(state.status, AuthStatus.authenticated);
    expect(state.user?.email, 'new@example.com');
    expect(repository.lastPrivacyConsent, isTrue);
  });

  test('logout clears the session even if the server call fails', () async {
    final repository = FakeAuthRepository(
      restoredUser: testUser(),
      logoutError: const ApiException(
        kind: ApiErrorKind.network,
        code: 'network_unavailable',
        message: 'Offline',
      ),
    );
    final container = _container(repository: repository);
    await container.read(authControllerProvider.future);

    await expectLater(
      container.read(authControllerProvider.notifier).logout(),
      throwsA(isA<ApiException>()),
    );

    final state = container.read(authControllerProvider).requireValue;
    expect(state.isUnauthenticated, isTrue);
    expect(repository.logoutCalls, 1);
  });

  test('forgotPassword and resetPassword delegate to the repository', () async {
    final repository = FakeAuthRepository(restoredUser: testUser());
    final container = _container(repository: repository);
    await container.read(authControllerProvider.future);
    final notifier = container.read(authControllerProvider.notifier);

    await notifier.forgotPassword(email: 'patient@example.com');
    await notifier.resetPassword(
      email: 'patient@example.com',
      token: 'token-1',
      newPassword: 'NewPassword123!',
    );

    expect(repository.lastForgotEmail, 'patient@example.com');
    expect(repository.lastResetEmail, 'patient@example.com');
    expect(repository.lastResetToken, 'token-1');
    expect(repository.lastResetPassword, 'NewPassword123!');
    expect(
      container.read(authControllerProvider).requireValue.isUnauthenticated,
      isTrue,
    );
  });
}
