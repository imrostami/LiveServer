#!/usr/bin/env bash
set -euo pipefail

SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
PROJECT_ROOT="$SCRIPT_DIR"
CSPROJ="$PROJECT_ROOT/src/LiveServer/LiveServer.csproj"
PACKAGE_SOURCE="$PROJECT_ROOT/src/LiveServer/bin/Release"
LOG_FILE="$PROJECT_ROOT/update_liveserver.log"

: > "$LOG_FILE"
exec > >(tee -a "$LOG_FILE") 2>&1

echo "[$(date '+%Y-%m-%d %H:%M:%S')] Starting LiveServer update..."

if [[ ! -f "$CSPROJ" ]]; then
    echo "Project file not found: $CSPROJ"
    exit 1
fi

echo "Uninstalling previous LiveServer global tool (if installed)..."
dotnet tool uninstall -g LiveServer || true

echo "Packing new LiveServer..."
dotnet pack "$CSPROJ" -c Release

echo "Installing new LiveServer global tool..."
dotnet tool install -g LiveServer --add-source "$PACKAGE_SOURCE"

echo "Verifying installation..."
liveserver --version

echo "[$(date '+%Y-%m-%d %H:%M:%S')] Done. Log saved to: $LOG_FILE"
