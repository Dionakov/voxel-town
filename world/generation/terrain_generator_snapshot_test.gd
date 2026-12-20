@tool
class_name TerrainGeneratorSnapshotTest extends RefCounted
## Generates a fixed set of chunks and compares a hash of each with the saved baseline, then
## times the generator. Run: TerrainGeneratorSnapshotTest.run_all() (execute_script).
## Delete BASELINE_PATH to record a new baseline.

const BASELINE_PATH: String = "user://terrain_generator_snapshot.json"
const SEED: int = 3293283
const TIMING_PASSES: int = 5

static func run_all() -> void:
	var generator: TerrainGenerator = TerrainGenerator.new(SEED)
	var positions: Array[Vector3i] = _build_positions()
	var hashes: Dictionary = {}
	for chunk_position: Vector3i in positions:
		hashes[var_to_str(chunk_position)] = _hash_chunk(generator.generate(chunk_position))

	if not FileAccess.file_exists(BASELINE_PATH):
		var file: FileAccess = FileAccess.open(BASELINE_PATH, FileAccess.WRITE)
		file.store_string(JSON.stringify(hashes))
		print("Terrain snapshot: baseline recorded for %d chunks" % hashes.size())
	else:
		var baseline: Dictionary = JSON.parse_string(FileAccess.get_file_as_string(BASELINE_PATH))
		var failures: int = 0
		for key: String in hashes:
			if baseline.get(key) != hashes[key]:
				failures += 1
				printerr("Terrain snapshot mismatch: %s" % key)
		if baseline.size() != hashes.size():
			failures += 1
			printerr("Terrain snapshot: %d cases, baseline has %d" % [hashes.size(), baseline.size()])
		print("Terrain snapshot: %s" % ("all %d chunks match" % hashes.size() if failures == 0 else "%d FAILED" % failures))

	_time(generator, positions)

## Spawn area (with the test node at column 15, 15) and a mountain area with rock, snow and
## the tree line.
static func _build_positions() -> Array[Vector3i]:
	var positions: Array[Vector3i] = []
	for z: int in range(-2, 2):
		for x: int in range(-2, 2):
			for y: int in range(2, 8):
				positions.append(Vector3i(x, y, z))
	for z: int in range(5, 9):
		for x: int in range(-50, -46):
			for y: int in range(3, 9):
				positions.append(Vector3i(x, y, z))
	return positions

static func _hash_chunk(data: ChunkData) -> String:
	var bytes: PackedByteArray = data.blocks.duplicate()
	bytes.append_array(var_to_bytes([data.air_count, data.is_enclosed, data.node_anchors]))
	var context: HashingContext = HashingContext.new()
	context.start(HashingContext.HASH_SHA256)
	context.update(bytes)
	return context.finish().hex_encode()

static func _time(generator: TerrainGenerator, positions: Array[Vector3i]) -> void:
	var pass_durations: Array[int] = []
	for pass_index: int in TIMING_PASSES:
		var start: int = Time.get_ticks_usec()
		for chunk_position: Vector3i in positions:
			generator.generate(chunk_position)
		pass_durations.append(Time.get_ticks_usec() - start)
	pass_durations.sort()
	var best_ms: float = pass_durations[0] / 1000.0 / positions.size()
	var median_ms: float = pass_durations[TIMING_PASSES / 2] / 1000.0 / positions.size()
	print("Terrain timing: %d chunks, per chunk best %.3f ms, median %.3f ms" % [positions.size(), best_ms, median_ms])
