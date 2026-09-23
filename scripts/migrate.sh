#!/usr/bin/env bash
# ViTale — áp dụng EF Core migration như một bước riêng trong CI/CD.
# Yêu cầu: DB_CONNECTION_STRING đã được export.
set -euo pipefail

BACKEND_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")/../backend" && pwd)"
cd "$BACKEND_DIR"

: "${DB_CONNECTION_STRING:?DB_CONNECTION_STRING must be set}"
: "${JWT_SECRET:?JWT_SECRET must be set (Program.cs validates it at startup)}"

if ! command -v dotnet-ef >/dev/null 2>&1; then
  echo ">> installing dotnet-ef"
  dotnet tool install --global dotnet-ef --version 9.0.6
  export PATH="$PATH:$HOME/.dotnet/tools"
fi

echo ">> pending migrations:"
dotnet ef migrations list --project Infrastructure --startup-project WebApi

echo ">> applying migrations"
dotnet ef database update --project Infrastructure --startup-project WebApi

echo ">> done"
