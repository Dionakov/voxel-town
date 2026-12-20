.PHONY: test snapshots hooks

SNAPSHOT_TESTS = res://world/chunks/meshing/chunk_mesher_snapshot_test.gd res://world/generation/terrain_generator_snapshot_test.gd

# make test                    every suite
# make test TESTS=res://items  one file or folder (space-separated for several)
# make test VERBOSE=1          full gdUnit4 output
test:
	@VERBOSE=$(VERBOSE) dev/run_tests.sh $(TESTS)

# Re-record the snapshot baselines after an intended change to the terrain or the meshes.
# Review the JSON diff before committing it.
snapshots:
	@UPDATE_SNAPSHOTS=1 dev/run_tests.sh $(SNAPSHOT_TESTS)

# Run the tests before every commit (once per clone).
hooks:
	git config core.hooksPath dev/git-hooks
