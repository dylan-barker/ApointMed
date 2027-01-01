#!/usr/bin/env bash
set -euo pipefail

ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"

docker run --rm \
  -v "$ROOT:/repo" \
  -w /repo \
  zricethezav/gitleaks:v8.30.1 \
  detect --source . --config .gitleaks.toml --redact --verbose
