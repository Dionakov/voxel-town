extends GdUnitTestSuite

const MAX_DISTANCE = 5.0
const EPSILON = 0.0001


func test_hits_the_face_it_enters(start: Vector3, direction: Vector3, block: Vector3i, normal: Vector3i, test_parameters: Array = [
	[Vector3(2.25, 1.5, 0.5), Vector3(0.8, 0.6, 0), Vector3i(4, 2, 0), Vector3i(-1, 0, 0)], # XY diagonal, side face
	[Vector3(2.25, 1.5, 0.5), Vector3(0.8, 0.6, 0), Vector3i(4, 3, 0), Vector3i(0, -1, 0)], # XY diagonal, bottom face
	[Vector3(0.5, 5.5, 0.5), Vector3(0, -1, 0), Vector3i(0, 2, 0), Vector3i(0, 1, 0)], # straight down
	[Vector3(-0.5, 0.5, 0.5), Vector3(-1, 0, 0), Vector3i(-3, 0, 0), Vector3i(1, 0, 0)], # -X from a negative start
	[Vector3(0.5, 0.5, 0.5), Vector3(0, 0, 1), Vector3i(0, 0, 3), Vector3i(0, 0, -1)], # +Z
	[Vector3(0.5, 0.5, 0.5), Vector3(0, 0, -1), Vector3i(0, 0, -3), Vector3i(0, 0, 1)], # -Z
	[Vector3(-0.9, 0.5, 0.5), Vector3(1, 0, 0), Vector3i(4, 0, 0), Vector3i(-1, 0, 0)], # just inside reach (4.9 m)
	[Vector3(0.5, 0.5, 2.0), Vector3(1, 0, 0), Vector3i(2, 0, 2), Vector3i(-1, 0, 0)], # integer start on a still axis
	[Vector3(0.5, 3.5, 0.5), Vector3(-0.3, -0.8, 0.5), Vector3i(-1, -1, 2), Vector3i(0, 1, 0)], # 3-axis diagonal, top face
	# Off-centre starts: the + and - walls are at different distances.
	[Vector3(0.2, 1.6, 0.7), Vector3(-1, -0.2, 0), Vector3i(-3, 1, 0), Vector3i(1, 0, 0)],
	[Vector3(0.2, 3.9, 0.7), Vector3(-0.3, -0.8, 0.5), Vector3i(-1, 1, 1), Vector3i(0, 1, 0)],
	[Vector3(0.9, 1.6, 0.1), Vector3(0.6, -0.5, -0.6), Vector3i(1, 0, -1), Vector3i(0, 1, 0)],
]) -> void:
	var hit: VoxelRaycast.Hit = _raycast_to(start, direction, block)
	assert_bool(hit.no_hit).append_failure_message("expected a hit").is_false()
	assert_vector(hit.position).is_equal(block)
	assert_vector(hit.normal).is_equal(normal)
	assert_float(hit.distance).is_equal_approx(_distance_to_face(start, direction, block, normal), EPSILON)


func test_misses(start: Vector3, direction: Vector3, block: Vector3i, test_parameters: Array = [
	[Vector3(0.5, 0.5, 0.5), Vector3(1, 0, 0), Vector3i(9, 0, 0)], # +X beyond reach
	[Vector3(0.5, 0.5, 0.5), Vector3(-1, 0, 0), Vector3i(-9, 0, 0)], # -X beyond reach (8.5 m)
	[Vector3(0.5, 0.5, 0.5), Vector3.ZERO, Vector3i(1, 0, 0)], # zero direction
]) -> void:
	assert_bool(_raycast_to(start, direction, block).no_hit).is_true()


## Checks the oracle itself against distances worked out by hand.
func test_distance_to_face_oracle() -> void:
	assert_float(_distance_to_face(Vector3(0.5, 5.5, 0.5), Vector3(0, -1, 0), Vector3i(0, 2, 0), Vector3i(0, 1, 0))).is_equal_approx(2.5, EPSILON)
	assert_float(_distance_to_face(Vector3(-0.5, 0.5, 0.5), Vector3(-1, 0, 0), Vector3i(-3, 0, 0), Vector3i(1, 0, 0))).is_equal_approx(1.5, EPSILON)
	assert_float(_distance_to_face(Vector3(-0.9, 0.5, 0.5), Vector3(1, 0, 0), Vector3i(4, 0, 0), Vector3i(-1, 0, 0))).is_equal_approx(4.9, EPSILON)


func _raycast_to(start: Vector3, direction: Vector3, block: Vector3i) -> VoxelRaycast.Hit:
	return VoxelRaycast.raycast(start, direction, MAX_DISTANCE,
		func(position: Vector3) -> bool: return Vector3i(position) == block)


## Distance along the ray from start to the face of block that normal points out of.
## Independent of the DDA: it intersects the ray with that face's plane directly.
func _distance_to_face(start: Vector3, direction: Vector3, block: Vector3i, normal: Vector3i) -> float:
	var axis: int = normal.abs().max_axis_index()
	# A block spans [block, block + 1] on each axis: +normal is its far side, -normal its near side
	var face_coordinate: float = block[axis] + (1 if normal[axis] > 0 else 0)
	return (face_coordinate - start[axis]) / direction.normalized()[axis]
