@tool
extends EditorScript
## Tests for VoxelRaycast. Open this script and use File > Run (Ctrl+Shift+X).

const MAX_DISTANCE = 5.0


func _run() -> void:
	run_all()


## Returns the number of failed test cases.
static func run_all() -> int:
	var no_hit: VoxelRaycast.Hit = VoxelRaycast.Hit.build_no_hit()
	var test_cases: Array[Dictionary] = [
		{"name": "XY diagonal, enters side face", "start": Vector3(2.25, 1.5, 0.5), "direction": Vector3(0.8, 0.6, 0), "block": Vector3(4, 2, 0), "expected_hit": VoxelRaycast.Hit.build_hit(Vector3(4, 2, 0), Vector3(-1, 0, 0))},
		{"name": "XY diagonal, enters bottom face", "start": Vector3(2.25, 1.5, 0.5), "direction": Vector3(0.8, 0.6, 0), "block": Vector3(4, 3, 0), "expected_hit": VoxelRaycast.Hit.build_hit(Vector3(4, 3, 0), Vector3(0, -1, 0))},
		{"name": "straight down -Y", "start": Vector3(0.5, 5.5, 0.5), "direction": Vector3(0, -1, 0), "block": Vector3(0, 2, 0), "expected_hit": VoxelRaycast.Hit.build_hit(Vector3(0, 2, 0), Vector3(0, 1, 0))},
		{"name": "-X from negative start", "start": Vector3(-0.5, 0.5, 0.5), "direction": Vector3(-1, 0, 0), "block": Vector3(-3, 0, 0), "expected_hit": VoxelRaycast.Hit.build_hit(Vector3(-3, 0, 0), Vector3(1, 0, 0))},
		{"name": "+X target beyond reach", "start": Vector3(0.5, 0.5, 0.5), "direction": Vector3(1, 0, 0), "block": Vector3(9, 0, 0), "expected_hit": no_hit},
		{"name": "+Z axis", "start": Vector3(0.5, 0.5, 0.5), "direction": Vector3(0, 0, 1), "block": Vector3(0, 0, 3), "expected_hit": VoxelRaycast.Hit.build_hit(Vector3(0, 0, 3), Vector3(0, 0, -1))},
		{"name": "-Z axis", "start": Vector3(0.5, 0.5, 0.5), "direction": Vector3(0, 0, -1), "block": Vector3(0, 0, -3), "expected_hit": VoxelRaycast.Hit.build_hit(Vector3(0, 0, -3), Vector3(0, 0, 1))},
		{"name": "-X target beyond reach (8.5 m)", "start": Vector3(0.5, 0.5, 0.5), "direction": Vector3(-1, 0, 0), "block": Vector3(-9, 0, 0), "expected_hit": no_hit},
		{"name": "+X from negative start, target just inside reach (4.9 m)", "start": Vector3(-0.9, 0.5, 0.5), "direction": Vector3(1, 0, 0), "block": Vector3(4, 0, 0), "expected_hit": VoxelRaycast.Hit.build_hit(Vector3(4, 0, 0), Vector3(-1, 0, 0))},
		{"name": "integer start on an axis the ray doesn't move along", "start": Vector3(0.5, 0.5, 2.0), "direction": Vector3(1, 0, 0), "block": Vector3(2, 0, 2), "expected_hit": VoxelRaycast.Hit.build_hit(Vector3(2, 0, 2), Vector3(-1, 0, 0))},
		{"name": "3-axis diagonal, enters top face (~4.33 m)", "start": Vector3(0.5, 3.5, 0.5), "direction": Vector3(-0.3, -0.8, 0.5), "block": Vector3(-1, -1, 2), "expected_hit": VoxelRaycast.Hit.build_hit(Vector3(-1, -1, 2), Vector3(0, 1, 0))},
		# Off-centre starts: the + and - walls are at different distances
		{"name": "-X/-Y diagonal, off-centre start (~2.24 m)", "start": Vector3(0.2, 1.6, 0.7), "direction": Vector3(-1, -0.2, 0), "block": Vector3(-3, 1, 0), "expected_hit": VoxelRaycast.Hit.build_hit(Vector3(-3, 1, 0), Vector3(1, 0, 0))},
		{"name": "3-axis diagonal, off-centre start (~2.35 m)", "start": Vector3(0.2, 3.9, 0.7), "direction": Vector3(-0.3, -0.8, 0.5), "block": Vector3(-1, 1, 1), "expected_hit": VoxelRaycast.Hit.build_hit(Vector3(-1, 1, 1), Vector3(0, 1, 0))},
		{"name": "+X/-Y/-Z diagonal, off-centre start (~1.18 m)", "start": Vector3(0.9, 1.6, 0.1), "direction": Vector3(0.6, -0.5, -0.6), "block": Vector3(1, 0, -1), "expected_hit": VoxelRaycast.Hit.build_hit(Vector3(1, 0, -1), Vector3(0, 1, 0))},
		{"name": "zero direction", "start": Vector3(0.5, 0.5, 0.5), "direction": Vector3.ZERO, "block": Vector3(1, 0, 0), "expected_hit": no_hit},
	]

	var failures: int = 0
	for test_case: Dictionary in test_cases:
		var block: Vector3 = test_case["block"]
		var expected: VoxelRaycast.Hit = test_case["expected_hit"]
		var hit: VoxelRaycast.Hit = VoxelRaycast.raycast(test_case["start"], test_case["direction"], MAX_DISTANCE,
			func(position: Vector3) -> bool: return position == block)

		if hit.equals(expected):
			print("[", test_case["name"], "] SUCCESS")
		else:
			failures += 1
			printerr("[", test_case["name"], "] FAILURE: expected ", expected, " but got ", hit, " for test case ", test_case)

	print("%d/%d passed" % [test_cases.size() - failures, test_cases.size()])
	return failures
