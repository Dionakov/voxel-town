#!/bin/bash
# Runs gdUnit4 test suites headless. Exit 0 when they pass, 1 otherwise.
# Usage:  dev/run_tests.sh [res://path ...]   (default: every suite in res://)
# Env:    GODOT_BIN  path to the Godot binary (otherwise looked up in the usual places)
#         VERBOSE=1  print the full gdUnit4 output even when everything passes

set -u
root="$(cd "$(dirname "$0")/.." && pwd)"

find_godot() {
	if [ -n "${GODOT_BIN:-}" ]; then echo "$GODOT_BIN"; return; fi
	for candidate in \
		"/Applications/Godot.app/Contents/MacOS/Godot" \
		"$HOME/Applications/Godot.app/Contents/MacOS/Godot" \
		"$HOME/Downloads/Godot.app/Contents/MacOS/Godot"; do
		if [ -x "$candidate" ]; then echo "$candidate"; return; fi
	done
	command -v godot 2>/dev/null
}

godot="$(find_godot)"
if [ -z "$godot" ] || [ ! -x "$godot" ]; then
	echo "run_tests: Godot not found. Set GODOT_BIN to the Godot binary." >&2
	exit 1
fi

# gdUnit4 trusts Godot's class cache to tell test suites apart, and only the editor or an
# import updates it: refresh it when a script changed outside the editor (git, the shell, a
# fresh clone) or a suite can be skipped without any error.
class_cache="$root/.godot/global_script_class_cache.cfg"
if [ ! -f "$class_cache" ] || [ -n "$(find "$root" -name '*.gd' -newer "$class_cache" -not -path "$root/.godot/*" -print -quit)" ]; then
	echo "run_tests: scripts changed outside the editor, refreshing Godot's class cache..." >&2
	"$godot" --headless --path "$root" --import > /dev/null 2>&1
	touch "$class_cache"
fi

suites=()
for path in "${@:-res://}"; do
	suites+=(-a "$path")
done

log="$(mktemp -t gdunit)"
trap 'rm -f "$log"' EXIT

# -c runs every test instead of stopping at the first failure.
# --remote-debug to a closed port stops Godot from opening its interactive debugger on script errors.
"$godot" --headless --path "$root" -s -d --remote-debug tcp://127.0.0.1:0 \
	res://addons/gdUnit4/bin/GdUnitCmdTool.gd --ignoreHeadlessMode -c "${suites[@]}" > "$log" 2>&1
status=$?
if [ "$status" -ne 0 ] && [ "$status" -ne 101 ]; then
	echo "run_tests: gdUnit4 exit code $status" >> "$log"
fi

clean_output() { sed 's/\x1b\[[0-9;]*[a-zA-Z]//g' "$log" | grep -vE "remote|Remote|connect_to_host|create_tcp"; }
summary() { clean_output | grep -E "Overall Summary|Executed test"; }

if [ "${VERBOSE:-0}" = "1" ]; then
	clean_output
fi

# gdUnit4 exits 0 when it finds nothing to run: treat a suite that didn't run as a failure.
if [ "$status" -eq 0 ] || [ "$status" -eq 101 ]; then
	if clean_output | grep -q "No test cases found"; then
		echo "run_tests: no test cases found in: $*" >&2
		status=1
	elif [ $# -eq 0 ]; then
		expected=$(grep -rlE "^extends GdUnitTestSuite" "$root" --include='*.gd' --exclude-dir=.godot --exclude-dir=addons | wc -l | tr -d ' ')
		executed=$(clean_output | sed -nE 's/^Executed test suites: \(([0-9]+)\/[0-9]+\).*/\1/p')
		if [ "$executed" != "$expected" ]; then
			echo "run_tests: $expected test suites in the project but ${executed:-0} ran." >&2
			status=1
		fi
	fi
fi

case $status in
	0)
		summary
		;;
	101)
		summary
		echo "run_tests: passed with warnings (orphan nodes)." >&2
		;;
	*)
		[ "${VERBOSE:-0}" = "1" ] || clean_output >&2
		echo "" >&2
		echo "run_tests: tests failed." >&2
		exit 1
		;;
esac
