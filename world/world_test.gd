@tool
extends EditorScript

func _run() -> void:
	var failures: int = run_all()
	print("World tests: %s" % ("all passed" if failures == 0 else "%d failed" % failures))


## Returns the number of failed test cases.
static func run_all() -> int:
	return test_to_block_position() + test_block_to_chunk_and_local_position()


static func test_to_block_position() -> int:
	var test_cases: Array[Dictionary] = [
		{"name": "should return the block position for positive values", "world_position": Vector3(2.25, 1.5, 0.5), "expected_block_position": Vector3i(2, 1, 0)},
		{"name": "should return the block position for negative values", "world_position": Vector3(-2.25, 1.5, 0.5), "expected_block_position": Vector3i(-3, 1, 0)},
		{"name": "should return the block position for whole values", "world_position": Vector3(-2, 1, 0), "expected_block_position": Vector3i(-2, 1, 0)},
		{"name": "2.2 table: just below zero", "world_position": Vector3(-0.3, 4.9, 0.0), "expected_block_position": Vector3i(-1, 4, 0)},
	]

	var failures: int = 0
	for test_case: Dictionary in test_cases:
		var actual: Vector3i = WorldCoords.world_to_block(test_case["world_position"])
		failures += _check(test_case["name"], test_case["expected_block_position"], actual)
	return failures


static func test_block_to_chunk_and_local_position() -> int:
	var test_cases: Array[Dictionary] = [
		{"name": "origin", "block": Vector3i(0, 0, 0), "chunk": Vector3i(0, 0, 0), "local": Vector3i(0, 0, 0)},
		{"name": "last block of chunk 0", "block": Vector3i(15, 15, 15), "chunk": Vector3i(0, 0, 0), "local": Vector3i(15, 15, 15)},
		{"name": "first block of chunk 1", "block": Vector3i(16, 0, 0), "chunk": Vector3i(1, 0, 0), "local": Vector3i(0, 0, 0)},
		{"name": "just below zero", "block": Vector3i(-1, 4, 0), "chunk": Vector3i(-1, 0, 0), "local": Vector3i(15, 4, 0)},
		{"name": "first block of chunk -1", "block": Vector3i(-16, 0, 0), "chunk": Vector3i(-1, 0, 0), "local": Vector3i(0, 0, 0)},
		{"name": "last block of chunk -2", "block": Vector3i(-17, -1, 33), "chunk": Vector3i(-2, -1, 2), "local": Vector3i(15, 15, 1)},
	]

	var failures: int = 0
	for test_case: Dictionary in test_cases:
		var block: Vector3i = test_case["block"]
		failures += _check(test_case["name"] + " (chunk)", test_case["chunk"], WorldCoords.block_to_chunk(block))
		failures += _check(test_case["name"] + " (local)", test_case["local"], WorldCoords.block_to_local(block))
		# Round trip: the chunk's origin plus the local position gives the block back.
		failures += _check(test_case["name"] + " (round trip)", block, WorldCoords.chunk_to_block(WorldCoords.block_to_chunk(block)) + WorldCoords.block_to_local(block))
	return failures


## Prints the result; returns 1 on failure, 0 on success.
static func _check(test_name: String, expected: Vector3i, actual: Vector3i) -> int:
	if actual == expected:
		print("SUCCESS [%s]" % test_name)
		return 0
	printerr("FAILURE [%s]: expected %s but got %s" % [test_name, expected, actual])
	return 1
