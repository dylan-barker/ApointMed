/// Tokens persisted between app launches.
class StoredTokens {
  const StoredTokens({
    required this.accessToken,
    required this.refreshToken,
    required this.accessTokenExpiresAtUtc,
    required this.refreshTokenExpiresAtUtc,
  });

  final String accessToken;
  final String refreshToken;
  final DateTime accessTokenExpiresAtUtc;
  final DateTime refreshTokenExpiresAtUtc;

  Map<String, dynamic> toJson() => {
    'accessToken': accessToken,
    'refreshToken': refreshToken,
    'accessTokenExpiresAtUtc': accessTokenExpiresAtUtc
        .toUtc()
        .toIso8601String(),
    'refreshTokenExpiresAtUtc': refreshTokenExpiresAtUtc
        .toUtc()
        .toIso8601String(),
  };

  static StoredTokens? fromJson(Map<String, dynamic> json) {
    final accessToken = json['accessToken'];
    final refreshToken = json['refreshToken'];
    final accessExpiry = json['accessTokenExpiresAtUtc'];
    final refreshExpiry = json['refreshTokenExpiresAtUtc'];
    if (accessToken is! String ||
        refreshToken is! String ||
        accessExpiry is! String ||
        refreshExpiry is! String) {
      return null;
    }

    final accessExpiresAt = DateTime.tryParse(accessExpiry);
    final refreshExpiresAt = DateTime.tryParse(refreshExpiry);
    if (accessToken.isEmpty ||
        refreshToken.isEmpty ||
        accessExpiresAt == null ||
        refreshExpiresAt == null) {
      return null;
    }

    return StoredTokens(
      accessToken: accessToken,
      refreshToken: refreshToken,
      accessTokenExpiresAtUtc: accessExpiresAt.toUtc(),
      refreshTokenExpiresAtUtc: refreshExpiresAt.toUtc(),
    );
  }
}

abstract interface class TokenStorage {
  Future<StoredTokens?> read();
  Future<void> write(StoredTokens tokens);
  Future<void> clear();
}

class InMemoryTokenStorage implements TokenStorage {
  StoredTokens? _tokens;

  @override
  Future<StoredTokens?> read() async => _tokens;

  @override
  Future<void> write(StoredTokens tokens) async {
    _tokens = tokens;
  }

  @override
  Future<void> clear() async {
    _tokens = null;
  }
}
