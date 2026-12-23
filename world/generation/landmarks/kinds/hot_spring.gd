@tool
class_name HotSpring extends Landmark
## Warm pools in the cold: magma glows under the water, and the ground around them is green.

const RIM: BlockType = preload("res://blocks/data/limestone_block.tres")
const WARM_GROUND: BlockType = preload("res://blocks/data/moss.tres")
const HEAT: BlockType = preload("res://blocks/data/magma.tres")
const POOL_DEPTH: int = 2

@export var pool_count: int = 3

func draw(plan: LandmarkPlan, rng: RandomNumberGenerator, shape: TerrainShape) -> void:
	var pools: Array[Vector3] = [Vector3(0, 0, 4.2)]
	var first_angle: float = rng.randf() * TAU
	for index: int in range(1, pool_count):
		var middle: Vector2 = Vector2.from_angle(first_angle + (index - 1) * rng.randf_range(1.8, 3.0)) * 7.0
		pools.append(Vector3(middle.x, middle.y, rng.randf_range(2.2, 3.0)))
	for z: int in range(-reach, reach + 1):
		for x: int in range(-reach, reach + 1):
			var from_shore: float = INF
			var pool: Vector3
			for candidate: Vector3 in pools:
				var distance: float = Vector2(x, z).distance_to(Vector2(candidate.x, candidate.y)) - candidate.z
				if distance < from_shore:
					from_shore = distance
					pool = candidate
			_draw_column(plan, Vector2i(x, z), from_shore + rng.randf() * 0.5, _get_water_level(plan, pool, shape), shape)

## Each pool is as low as the lowest ground around it, so its rim holds the water.
func _get_water_level(plan: LandmarkPlan, pool: Vector3, shape: TerrainShape) -> int:
	var lowest: int = shape.get_surface_height(plan.origin.x + roundi(pool.x), plan.origin.z + roundi(pool.y))
	for step: int in 8:
		var edge: Vector2 = Vector2(pool.x, pool.y) + Vector2.from_angle(step * TAU / 8.0) * pool.z
		lowest = mini(lowest, shape.get_surface_height(plan.origin.x + roundi(edge.x), plan.origin.z + roundi(edge.y)))
	return lowest - plan.origin.y

func _draw_column(plan: LandmarkPlan, column: Vector2i, from_shore: float, water_level: int, shape: TerrainShape) -> void:
	var ground: int = shape.get_surface_height(plan.origin.x + column.x, plan.origin.z + column.y) - plan.origin.y
	if from_shore < 0.0:
		plan.put_box(Vector3i(column.x, water_level, column.y), Vector3i(column.x, maxi(ground, water_level), column.y), BlockRegistry.AIR_ID)
		plan.put_box(Vector3i(column.x, water_level - POOL_DEPTH, column.y), Vector3i(column.x, water_level - 1, column.y), BlockRegistry.WATER_ID)
		var bed: BlockType = HEAT if from_shore < -1.5 else RIM
		plan.put(Vector3i(column.x, water_level - POOL_DEPTH - 1, column.y), bed.get_id())
	elif from_shore < 1.6:
		plan.put_box(Vector3i(column.x, water_level - POOL_DEPTH - 1, column.y), Vector3i(column.x, maxi(ground, water_level) - 1, column.y), RIM.get_id())
	elif from_shore < 4.0 and Vector2(column).length() <= reach:
		plan.put(Vector3i(column.x, ground - 1, column.y), WARM_GROUND.get_id())
