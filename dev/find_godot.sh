# Sourced by the scripts in dev/: prints the path of the .NET Godot binary, or nothing.
# Env: GODOT_BIN overrides the search.
find_godot() {
	if [ -n "${GODOT_BIN:-}" ]; then echo "$GODOT_BIN"; return; fi
	for folder in "/Applications" "$HOME/Applications" "$HOME/Downloads"; do
		candidate="$folder/Godot_mono.app/Contents/MacOS/Godot"
		if [ -x "$candidate" ]; then echo "$candidate"; return; fi
	done
	command -v godot-mono 2>/dev/null || command -v godot 2>/dev/null
}

# Godot runs the last build: call this before starting it from a script.
build_game() {
	if ! dotnet build "$1/VoxelTown.csproj" --verbosity quiet --nologo >&2; then
		echo "The C# build failed." >&2
		return 1
	fi
}
