@tool
extends EditorScript

func _run() -> void:
	test_to_block_position()

static func test_to_block_position() -> void:
	var test_cases: Array[Dictionary] = [
		{"name": "should return the block position for positive values", "world_position": Vector3(2.25, 1.5, 0.5), "expected_block_position": Vector3i(2, 1, 0)},
		{"name": "should return the block position for negative values", "world_position": Vector3(-2.25, 1.5, 0.5), "expected_block_position": Vector3i(-3, 1, 0)},
		{"name": "should return the block position for whole values", "world_position": Vector3(-2, 1, 0), "expected_block_position": Vector3i(-2, 1, 0)},
	]

	for test_case in test_cases:
		var actual: Vector3i = World.to_block_position(test_case["world_position"])
		if actual == test_case["expected_block_position"]:
			print("SUCCESS [%s]" % test_case["name"])
		else:
			printerr("FAILURE [%s]: expected %s but got %s" % [test_case["name"], test_case["expected_block_position"], actual])
