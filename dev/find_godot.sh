# Sourced by the scripts in dev/: prints the path of the Godot binary, or nothing.
# Env: GODOT_BIN overrides the search.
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
