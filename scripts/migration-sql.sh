#!/usr/bin/env bash
set -euo pipefail

ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
mkdir -p "$ROOT/artifacts"

dotnet ef migrations script \
  --idempotent \
  --project "$ROOT/backend/AppointMed.Api" \
  --startup-project "$ROOT/backend/AppointMed.Api" \
  --output "$ROOT/artifacts/migrations.sql"

echo "Review $ROOT/artifacts/migrations.sql before deploying."
