#!/usr/bin/env bash
set -euo pipefail

ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
ENV_FILE="${ENV_FILE:-$ROOT/.env.production}"
COMPOSE_FILE="${COMPOSE_FILE:-$ROOT/docker-compose.prod.yml}"
BACKUP_FILE="${1:-}"

if [[ -z "$BACKUP_FILE" || ! -f "$BACKUP_FILE" ]]; then
  echo "Usage: $0 <backup-file>" >&2
  exit 1
fi
if [[ ! -f "$ENV_FILE" ]]; then
  echo "Missing env file: $ENV_FILE" >&2
  exit 1
fi

RESTORE_DB="appointmed_restore_$(date -u +%Y%m%d%H%M%S)_$RANDOM"
compose() {
  docker compose --env-file "$ENV_FILE" -f "$COMPOSE_FILE" "$@"
}

cleanup() {
  compose exec -T postgres sh -c 'dropdb --if-exists -U "$POSTGRES_USER" "$1"' \
    sh "$RESTORE_DB" > /dev/null 2>&1 || true
}
trap cleanup EXIT

compose exec -T postgres pg_restore --list < "$BACKUP_FILE" > /dev/null
compose exec -T postgres sh -c 'createdb -U "$POSTGRES_USER" "$1"' sh "$RESTORE_DB"
compose exec -T postgres sh -c \
  'pg_restore -U "$POSTGRES_USER" -d "$1" --no-owner --no-privileges --exit-on-error' \
  sh "$RESTORE_DB" < "$BACKUP_FILE"

restored_tables="$(compose exec -T postgres sh -c '
  psql -U "$POSTGRES_USER" -d "$1" -v ON_ERROR_STOP=1 -Atc "
    SELECT count(*) FROM information_schema.tables
    WHERE table_schema = '\''public'\''
      AND table_name IN ('\''AspNetUsers'\'', '\''Bookings'\'', '\''PrivacyRequests'\'', '\''AuditLogs'\'');
  "
' sh "$RESTORE_DB")"
restored_migrations="$(compose exec -T postgres sh -c '
  psql -U "$POSTGRES_USER" -d "$1" -v ON_ERROR_STOP=1 -Atc \
    "SELECT count(*) FROM \"__EFMigrationsHistory\";"
' sh "$RESTORE_DB")"

if (( restored_tables < 3 || restored_migrations < 1 )); then
  echo "Restore verification failed: tables=$restored_tables migrations=$restored_migrations" >&2
  exit 1
fi

echo "Restore rehearsal succeeded: tables=$restored_tables migrations=$restored_migrations db=$RESTORE_DB"
