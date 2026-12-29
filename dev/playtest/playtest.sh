#!/bin/bash
# Runs a scene with scripted inputs, saves screenshots, prints frame times and errors.
# Usage:  dev/playtest/playtest.sh [--profile] [plan.json] [output folder]
#         --profile adds the cost of each GDScript function and engine server, not of C# methods.
#         The default plan is dev/playtest/example_plan.json.
# Env:    GODOT_BIN  path to the Godot binary (otherwise looked up in the usual places)
#
# Your saved worlds are safe: user:// points to a temporary folder, emptied of worlds each run.
# A game window opens and captures the mouse until the run ends.
#
# Plan, all optional. Times are in ms, from the moment the world has loaded:
#   scene        "res://main.tscn"
#   duration_ms  5000
#   vsync        true; false measures the real frame time
#   properties   exports of the scene's root, such as {"NewWorldSeed": 3293283}
#   inputs       {"at_ms", "hold_ms", "action": "move_forward"}, any action of the Input Map
#                {"at_ms", "look": [x, y]}, mouse motion in pixels
#                {"at_ms", "hold_ms", "click": [x, y]}; the player needs one first, to capture the mouse
#                Add "drag_to": [x, y] to a click to move the mouse there before letting go.
#   screenshots  {"at_ms", "name"}, saved as <output folder>/<name>.png

set -u
here="$(cd "$(dirname "$0")" && pwd)"
root="$(cd "$here/../.." && pwd)"
source "$here/../find_godot.sh"

is_profiling=0
if [ "${1:-}" = "--profile" ]; then is_profiling=1; shift; fi
plan="${1:-$here/example_plan.json}"
if [ ! -f "$plan" ]; then echo "playtest: no such plan: $plan" >&2; exit 1; fi
plan="$(cd "$(dirname "$plan")" && pwd)/$(basename "$plan")"

godot="$(find_godot)"
if [ -z "$godot" ] || [ ! -x "$godot" ]; then
	echo "playtest: Godot not found. Set GODOT_BIN to the .NET Godot binary." >&2
	exit 1
fi

build_game "$root" || exit 1
if [ ! -d "$root/.godot/imported" ]; then
	echo "playtest: first run in this clone, importing the project..." >&2
	"$godot" --headless --path "$root" --import > /dev/null 2>&1
fi

work="${TMPDIR:-/tmp}/voxel-town-playtest"
output="${2:-$work/output}"
mkdir -p "$work/home" "$output" || exit 1
output="$(cd "$output" && pwd)"
# Godot puts user:// under the home folder. Kept between runs for the shader cache.
export HOME="$work/home"
export XDG_DATA_HOME="$HOME/.local/share"
find "$HOME" -type d -path "*/app_userdata/*/worlds" -prune -exec rm -rf {} +

game_log="$output/game.log"
profile_log="$output/profile.log"
debug_arguments=()
listener=""
if [ "$is_profiling" = 1 ]; then
	"$godot" --headless --path "$root" -s res://dev/playtest/ProfilerListener.cs > "$profile_log" 2>&1 &
	listener=$!
	trap 'kill "$listener" 2>/dev/null' EXIT
	port=""
	for _ in $(seq 100); do
		port="$(sed -n 's/^LISTENING //p' "$profile_log")"
		[ -n "$port" ] && break
		sleep 0.1
	done
	if [ -z "$port" ]; then echo "playtest: the profiler listener didn't start, see $profile_log" >&2; exit 1; fi
	debug_arguments=(--remote-debug "tcp://127.0.0.1:$port")
fi

# In a subshell that outlives Godot, to hide the shell's "Killed" line (see _finish() in the driver).
( "$godot" --path "$root" -s res://dev/playtest/PlaytestDriver.cs ${debug_arguments[@]+"${debug_arguments[@]}"} \
	-- "$plan" "$output" > "$game_log" 2>&1; true ) 2> /dev/null
cat "$game_log"

if [ -n "$listener" ]; then
	wait "$listener"
	grep -v "^LISTENING" "$profile_log" | sed -n '/^PROFILE/,$p'
fi
echo "playtest: logs and screenshots in $output"
if ! grep -q "^PLAYTEST frames" "$game_log"; then
	echo "playtest: the run didn't finish." >&2
	exit 1
fi
