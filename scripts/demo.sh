#!/usr/bin/env bash
# One-command demo startup: API + Angular UI + MongoDB + PaymentApi + MockAgent,
# with idempotent demo seeding (tenant, demo users, PaymentApi, templates).
# Safe to run repeatedly. Stop with: docker compose down
set -euo pipefail
cd "$(dirname "$0")/.."
docker compose up --build "$@"
