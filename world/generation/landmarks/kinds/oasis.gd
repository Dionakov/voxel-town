@tool
class_name Oasis extends Landmark
## A pool with a green shore and palms, in the middle of the sand.

const PALM_LEAVES: BlockType = preload("res://blocks/data/palm_leaves.tres")
const REEDS: BlockType = preload("res://blocks/data/reeds.tres")

@export var pool_radius: float = 5.0
@export var palm_count: int = 5

func draw(plan: LandmarkPlan, rng: RandomNumberGenerator, _shape: TerrainShape) -> void:
	for z: int in range(-reach, reach + 1):
		for x: int in range(-reach, reach + 1):
			var from_center: float = Vector2(x, z).length() + sin(atan2(z, x) * 3.0) * 0.9
			if from_center > pool_radius + 3.2:
				continue
			plan.put_box(Vector3i(x, 0, z), Vector3i(x, 4, z), BlockRegistry.AIR_ID)
			plan.put(Vector3i(x, -4, z), BlockRegistry.DIRT_ID)
			var depth: int = 0 if from_center > pool_radius else (1 if from_center > pool_radius - 1.5 else 2)
			for y: int in range(-3, 0):
				var is_water: bool = y >= -depth
				plan.put(Vector3i(x, y, z), BlockRegistry.WATER_ID if is_water else (BlockRegistry.GRASS_ID if y == -1 else BlockRegistry.DIRT_ID))
			if depth == 0 and rng.randf() < 0.3:
				plan.put(Vector3i(x, 0, z), REEDS.get_id())
	for palm_index: int in palm_count:
		var angle: float = (palm_index + rng.randf_range(-0.3, 0.3)) * TAU / palm_count
		var foot: Vector2 = Vector2.from_angle(angle) * (pool_radius + 1.8)
		_draw_palm(plan, Vector3i(roundi(foot.x), 0, roundi(foot.y)), rng.randi_range(5, 8))

static func _draw_palm(plan: LandmarkPlan, foot: Vector3i, height: int) -> void:
	for y: int in height:
		plan.put(foot + Vector3i(0, y, 0), BlockRegistry.LOG_ID)
	var top: Vector3i = foot + Vector3i(0, height, 0)
	plan.put(top, PALM_LEAVES.get_id())
	for direction: Vector3i in [Vector3i.LEFT, Vector3i.RIGHT, Vector3i.FORWARD, Vector3i.BACK]:
		plan.put(top + direction, PALM_LEAVES.get_id())
		plan.put(top + direction * 2, PALM_LEAVES.get_id())
		plan.put(top + direction * 3 + Vector3i.DOWN, PALM_LEAVES.get_id())
