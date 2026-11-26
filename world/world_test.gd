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


## Prints the result; returns 1 on failure, 0 on success.
static func _check(test_name: String, expected: Vector3i, actual: Vector3i) -> int:
	if actual == expected:
		print("SUCCESS [%s]" % test_name)
		return 0
	printerr("FAILURE [%s]: expected %s but got %s" % [test_name, expected, actual])
	return 1
