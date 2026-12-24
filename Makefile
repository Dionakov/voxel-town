.PHONY: test start snapshots check format hooks

# make test                          every test
# make test TESTS=InventoryTest      one class or test (space-separated for several)
# make test VERBOSE=1                list every test
test:
	@VERBOSE=$(VERBOSE) dev/run_tests.sh $(TESTS)

# Re-record the snapshot baselines after an intended change to the terrain or the meshes.
# Review the JSON diff before committing it.
snapshots:
	@UPDATE_SNAPSHOTS=1 dev/run_tests.sh ChunkMesherSnapshotTest TerrainGeneratorSnapshotTest

# Start the game without a window, and fail if there is any error before the world has loaded.
start:
	@dev/check_start.sh

# Build with the style rules of .editorconfig. Any warning fails, with its file and line.
# --no-incremental, because a build that has nothing new to compile shows no warnings.
check:
	@dotnet build VoxelTown.csproj -p:CheckStyle=true --no-incremental --nologo --verbosity quiet

# Fix what can be fixed without a person: spaces, unused "using" lines, useless casts...
format:
	@dotnet format VoxelTown.sln --severity warn

# Before every commit, check the style and run the tests next to the changed files (once per clone).
hooks:
	git config core.hooksPath dev/git-hooks
