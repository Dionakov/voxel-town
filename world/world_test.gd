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
		var actual: Vector3i = World.to_block_position(test_case["world_position"])
		failures += _check(test_case["name"], test_case["expected_block_position"], actual)
	return failures


## The table from the 2.2 checkpoint.
static func test_block_to_chunk_and_local_position() -> int:
	var test_cases: Array[Dictionary] = [
		{"block_position": Vector3i(0, 5, 0), "expected_chunk_position": Vector3i(0, 0, 0), "expected_local_position": Vector3i(0, 5, 0)},
		{"block_position": Vector3i(15, 5, 16), "expected_chunk_position": Vector3i(0, 0, 1), "expected_local_position": Vector3i(15, 5, 0)},
		{"block_position": Vector3i(-1, 5, -1), "expected_chunk_position": Vector3i(-1, 0, -1), "expected_local_position": Vector3i(15, 5, 15)},
		{"block_position": Vector3i(-16, 5, -17), "expected_chunk_position": Vector3i(-1, 0, -2), "expected_local_position": Vector3i(0, 5, 15)},
	]

	var failures: int = 0
	for test_case: Dictionary in test_cases:
		var block_position: Vector3i = test_case["block_position"]
		failures += _check("chunk position of block %s" % block_position,
				test_case["expected_chunk_position"], World.block_to_chunk_position(block_position))
		failures += _check("local position of block %s" % block_position,
				test_case["expected_local_position"], World.block_to_local_position(block_position))
	return failures


## Prints the result; returns 1 on failure, 0 on success.
static func _check(test_name: String, expected: Vector3i, actual: Vector3i) -> int:
	if actual == expected:
		print("SUCCESS [%s]" % test_name)
		return 0
	printerr("FAILURE [%s]: expected %s but got %s" % [test_name, expected, actual])
	return 1
