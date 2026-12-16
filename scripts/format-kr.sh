#!/usr/bin/env bash
# Apply the repo's K&R C# brace style (.editorconfig) to every project.
# This is a formatting-only change; it does not alter behavior.
set -e

ROOT="$(cd "$(dirname "$0")/.." && pwd)"
cd "$ROOT" || exit 1

echo "[1/3] Formatting C# files (whitespace/brace style)..."
dotnet format SellWise.slnx whitespace

echo "[2/3] Building..."
dotnet build SellWise.slnx --nologo

echo "[3/3] Running unit tests..."
dotnet test SellWise.slnx --filter "FullyQualifiedName~Unit"

echo "K&R formatting complete."
