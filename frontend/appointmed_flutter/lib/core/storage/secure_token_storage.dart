import 'dart:convert';

import 'package:flutter_secure_storage/flutter_secure_storage.dart';

import 'token_storage.dart';

/// Stores auth tokens in the platform secure store (Keychain/Keystore).
class SecureTokenStorage implements TokenStorage {
  SecureTokenStorage({FlutterSecureStorage? storage})
    : _storage = storage ?? const FlutterSecureStorage();

  static const String _key = 'appointmed.auth_tokens';

  final FlutterSecureStorage _storage;

  @override
  Future<StoredTokens?> read() async {
    final raw = await _storage.read(key: _key);
    if (raw == null || raw.isEmpty) {
      return null;
    }

    try {
      final decoded = jsonDecode(raw);
      if (decoded is! Map<String, dynamic>) {
        await clear();
        return null;
      }
      final tokens = StoredTokens.fromJson(decoded);
      if (tokens == null) {
        await clear();
      }
      return tokens;
    } on FormatException {
      await clear();
      return null;
    }
  }

  @override
  Future<void> write(StoredTokens tokens) async {
    await _storage.write(key: _key, value: jsonEncode(tokens.toJson()));
  }

  @override
  Future<void> clear() async {
    await _storage.delete(key: _key);
  }
}
