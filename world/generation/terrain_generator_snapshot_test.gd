extends GdUnitTestSuite
## Generates a fixed set of chunks and compares a hash of each with the committed baseline.
## After an intended change to the terrain: make snapshots.

const BASELINE_PATH: String = "res://world/generation/terrain_generator_snapshot.json"
const SEED: int = 3293283
const SnapshotBaseline = preload("res://dev/tests/snapshot_baseline.gd")


func test_chunks_match_the_baseline() -> void:
	var generator: TerrainGenerator = TerrainGenerator.new(SEED)
	var hashes: Dictionary = {}
	for chunk_position: Vector3i in build_positions():
		hashes[var_to_str(chunk_position)] = _hash_chunk(generator.generate(chunk_position))
	assert_array(SnapshotBaseline.mismatches(BASELINE_PATH, hashes)) \
		.append_failure_message("terrain changed; if that's intended, run: make snapshots") \
		.is_empty()


## Spawn area, a starter node (iron, anchor at 35, 66, 7) and a mountain area with rock, snow
## and the tree line.
static func build_positions() -> Array[Vector3i]:
	var positions: Array[Vector3i] = []
	for z: int in range(-2, 2):
		for x: int in range(-2, 2):
			for y: int in range(2, 8):
				positions.append(Vector3i(x, y, z))
	for y: int in range(3, 6):
		positions.append(Vector3i(2, y, 0))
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
