@tool
class_name LandmarkPlan extends RefCounted
## The blocks of one landmark, by world position. AIR_ID clears what was there.

var landmark: Landmark
## The first air block above the ground, at the center.
var origin: Vector3i
var blocks: Dictionary[Vector3i, int] = {}
## Rich ore nodes, by the lowest corner of each. The blocks above don't cover them.
var node_anchors: Array[Vector3i] = []

func _init(planned_landmark: Landmark, center: Vector3i) -> void:
	landmark = planned_landmark
	origin = center

func put(offset: Vector3i, block_id: int) -> void:
	blocks[origin + offset] = block_id

func put_box(first: Vector3i, last: Vector3i, block_id: int) -> void:
	for y: int in range(first.y, last.y + 1):
		for z: int in range(first.z, last.z + 1):
			for x: int in range(first.x, last.x + 1):
				put(Vector3i(x, y, z), block_id)

## Down from the offset to the ground, so nothing floats on a slope.
func put_support(offset: Vector3i, block_id: int, shape: TerrainShape) -> void:
	var ground: int = shape.get_surface_height(origin.x + offset.x, origin.z + offset.z)
	for y: int in range(ground, origin.y + offset.y):
		blocks[Vector3i(origin.x + offset.x, y, origin.z + offset.z)] = block_id

func is_near(column: Vector2i) -> bool:
	return Vector2(column - Vector2i(origin.x, origin.z)).length() <= landmark.reach
