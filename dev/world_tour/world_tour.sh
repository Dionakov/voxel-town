#!/bin/bash
# Looks at generated worlds without playing them.
# Usage:  dev/world_tour/world_tour.sh map <seed> <blocks per side> <output.png> [blocks per pixel]
#         dev/world_tour/world_tour.sh photos <plan.json> <output folder>
#         dev/world_tour/world_tour.sh cost
# map:    the world seen from above, no window needed. Prints each biome's share.
# photos: opens the game and saves pictures; the plan format is at the top of Photographer.cs.
# cost:   how long whole chunk columns take to generate, over several seeds.
# Env:    GODOT_BIN  path to the Godot binary (otherwise looked up in the usual places)

set -u
here="$(cd "$(dirname "$0")" && pwd)"
root="$(cd "$here/../.." && pwd)"
source "$here/../find_godot.sh"
godot="$(find_godot)"
if [ -z "$godot" ]; then echo "world_tour: Godot not found. Set GODOT_BIN to the Godot binary." >&2; exit 1; fi
build_game "$root" || exit 1

absolute() { echo "$(cd "$(dirname "$1")" && pwd)/$(basename "$1")"; }

command="${1:-}"
case "$command" in
	map)
		"$godot" --headless --path "$root" -s res://dev/world_tour/WorldMap.cs -- "$2" "$3" "$(absolute "$4")" "${5:-2}"
		;;
	photos)
		mkdir -p "$3"
		( "$godot" --path "$root" -s res://dev/world_tour/Photographer.cs -- "$(absolute "$2")" "$(absolute "$3")"; true ) 2> /dev/null | grep PHOTO
		;;
	cost)
		"$godot" --headless --path "$root" -s res://dev/world_tour/ColumnCost.cs | grep COST
		;;
	*)
		sed -n '3,9p' "$0" >&2
		exit 1
		;;
esac
