#!/bin/bash
# Runs the gdUnit4 tests headless. Exit 0 when they pass, 1 otherwise.
# Usage:  dev/run_tests.sh [name ...]   A name is a class or a test, or a part of one: InventoryTest.
#                                       Default: every test.
# Env:    GODOT_BIN  path to the .NET Godot binary (otherwise looked up in the usual places)
#         NO_BUILD=1 test the last build, without building again
#         VERBOSE=1  list every test, not only the failures

set -u
root="$(cd "$(dirname "$0")/.." && pwd)"

source "$root/dev/find_godot.sh"

godot="$(find_godot)"
if [ -z "$godot" ] || [ ! -x "$godot" ]; then
	echo "run_tests: Godot not found. Set GODOT_BIN to the .NET Godot binary." >&2
	exit 1
fi
export GODOT_BIN="$godot"

if [ ! -d "$root/.godot/imported" ]; then
	echo "run_tests: first run in this clone, importing the project..." >&2
	build_game "$root" || exit 1
	"$godot" --headless --path "$root" --import > /dev/null 2>&1
fi

arguments=(--settings "$root/.runsettings" --nologo)
if [ $# -gt 0 ]; then
	filter="$(printf '|FullyQualifiedName~%s' "$@")"
	arguments+=(--filter "${filter:1}")
fi
if [ "${NO_BUILD:-0}" = "1" ]; then
	arguments+=(--no-build)
fi
if [ "${VERBOSE:-0}" = "1" ]; then
	arguments+=(--logger "console;verbosity=normal")
fi

dotnet test "$root/VoxelTown.csproj" "${arguments[@]}"
