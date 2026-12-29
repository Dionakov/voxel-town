#!/bin/bash
# Starts the title screen, then the game, without a window. Waits until the world has loaded, and fails if there was any error.
# The unit tests never start the whole game, so they can't see a mistake in Main.
# Env: GODOT_BIN  path to the .NET Godot binary (otherwise looked up in the usual places)
#
# Your saved worlds are safe: user:// points to a temporary folder.

set -u
root="$(cd "$(dirname "$0")/.." && pwd)"
source "$root/dev/find_godot.sh"

godot="$(find_godot)"
if [ -z "$godot" ] || [ ! -x "$godot" ]; then
	echo "check_start: Godot not found. Set GODOT_BIN to the .NET Godot binary." >&2
	exit 1
fi
build_game "$root" || exit 1
if [ ! -d "$root/.godot/imported" ]; then
	"$godot" --headless --path "$root" --import > /dev/null 2>&1
fi

home="$(mktemp -d)"
trap 'rm -rf "$home"' EXIT
log="$home/game.log"
HOME="$home" XDG_DATA_HOME="$home" "$godot" --headless --path "$root" --quit-after 60 > "$log" 2>&1
HOME="$home" XDG_DATA_HOME="$home" "$godot" --headless --path "$root" res://main.tscn --quit-after 1500 >> "$log" 2>&1

# Without a window, Godot can't capture the mouse or read the keyboard, and says so.
first="$(grep -n 'ERROR:' "$log" | grep -v 'Not supported by this display server' | head -1 | cut -d: -f1)"
if [ -n "$first" ]; then
	sed -n "$first,$((first + 20))p" "$log"
	echo "check_start: the game had errors. This is the first one." >&2
	exit 1
fi
if ! grep -q '^Loaded for' "$log"; then
	tail -20 "$log"
	echo "check_start: the world didn't load." >&2
	exit 1
fi
echo "check_start: the game starts and the world loads."
