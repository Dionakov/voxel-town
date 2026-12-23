.PHONY: test snapshots hooks

# make test                          every test
# make test TESTS=InventoryTest      one class or test (space-separated for several)
# make test VERBOSE=1                list every test
test:
	@VERBOSE=$(VERBOSE) dev/run_tests.sh $(TESTS)

# Re-record the snapshot baselines after an intended change to the terrain or the meshes.
# Review the JSON diff before committing it.
snapshots:
	@UPDATE_SNAPSHOTS=1 dev/run_tests.sh ChunkMesherSnapshotTest TerrainGeneratorSnapshotTest

# Run the tests before every commit (once per clone).
hooks:
	git config core.hooksPath dev/git-hooks
