#!/usr/bin/env bash
# Builds Oxide.Ext.FerritePort.dll and Carbon.Ext.FerritePort.dll into the dist folder.
#
# The launcher for Linux: it prepares the system with linux/setup.sh (git, the system libraries
# pwsh and .NET need, and pwsh itself on .NET 11), then runs Build-Extension.ps1 with the same
# parameters. On Windows, use Build-Extension.ps1 instead.
#
# For the parameters and the examples: ./Build-Extension.sh --help (or -h, -Help).
# The help needs nothing: it is shown without installing or downloading anything.
set -euo pipefail

FP_ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
# shellcheck source=linux/setup.sh
. "$FP_ROOT/linux/setup.sh"
script="$FP_ROOT/Build-Extension.ps1"

fp_normalize_arguments "$@"
set -- ${FP_ARGS[@]+"${FP_ARGS[@]}"}

if fp_wants_help "$@"; then
    fp_show_help "$script"
    exit 0
fi

fp_prepare
exec "$FERRITE_PWSH" -NoProfile -File "$script" "$@"
