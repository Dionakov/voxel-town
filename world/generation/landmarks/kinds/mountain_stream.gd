@tool
class_name MountainStream extends Landmark
## A spring high on a slope whose water falls from ledge to ledge down to a pool.

const LEAST_DROP: int = 11
const POOL_RADIUS: float = 3.5

func fits(column: Vector2i, shape: TerrainShape) -> bool:
	var top: int = shape.get_surface_height(column.x, column.y)
	if top > HIGHEST_GROUND or not _is_steep_around(column, top, shape):
		return false
	var path: Array[Vector2i] = _follow_slope(column, shape)
	var bottom: int = shape.get_surface_height(path[-1].x, path[-1].y)
	return top - bottom >= LEAST_DROP and bottom > RiverCarver.WATER_LEVEL

## Rules out most places before the slow walk down the slope.
func _is_steep_around(column: Vector2i, top: int, shape: TerrainShape) -> bool:
	for direction: Vector2i in [Vector2i.LEFT, Vector2i.RIGHT, Vector2i.UP, Vector2i.DOWN]:
		var edge: Vector2i = column + direction * (reach - 8)
		if top - shape.get_surface_height(edge.x, edge.y) >= LEAST_DROP:
			return true
	return false

func draw(plan: LandmarkPlan, _rng: RandomNumberGenerator, shape: TerrainShape) -> void:
	var spring: Vector2i = Vector2i(plan.origin.x, plan.origin.z)
	var path: Array[Vector2i] = _follow_slope(spring, shape)
	# The water never goes back up, even where the ground does.
	var water_y: int = plan.origin.y - 1
	for column: Vector2i in path:
		var ground: int = shape.get_surface_height(column.x, column.y)
		var next_water_y: int = mini(water_y, ground - 1)
		for side: Vector2i in [Vector2i.ZERO, Vector2i.RIGHT, Vector2i.DOWN, Vector2i.ONE]:
			_draw_water(plan, column + side, next_water_y, water_y, shape)
		water_y = next_water_y
	_draw_pool(plan, path[-1], water_y, shape)

## A column of water from the ledge above down to the ledge below, on a stone bed.
func _draw_water(plan: LandmarkPlan, column: Vector2i, bottom_y: int, top_y: int, shape: TerrainShape) -> void:
	var ground: int = shape.get_surface_height(column.x, column.y)
	plan.blocks[Vector3i(column.x, bottom_y - 1, column.y)] = BlockRegistry.STONE_ID
	for y: int in range(bottom_y, maxi(ground, top_y + 1)):
		var block: Vector3i = Vector3i(column.x, y, column.y)
		if y <= top_y:
			plan.blocks[block] = BlockRegistry.WATER_ID
		elif plan.blocks.get(block) != BlockRegistry.WATER_ID:
			plan.blocks[block] = BlockRegistry.AIR_ID

func _draw_pool(plan: LandmarkPlan, center: Vector2i, water_y: int, shape: TerrainShape) -> void:
	for z: int in range(-4, 5):
		for x: int in range(-4, 5):
			var from_center: float = Vector2(x, z).length()
			if from_center > POOL_RADIUS + 1.0:
				continue
			var column: Vector2i = center + Vector2i(x, z)
			var ground: int = shape.get_surface_height(column.x, column.y)
			var is_shore: bool = from_center > POOL_RADIUS
			for y: int in range(mini(ground, water_y - 2), water_y + 1):
				var is_bed: bool = y < water_y - 1
				plan.blocks[Vector3i(column.x, y, column.y)] = BlockRegistry.STONE_ID if is_shore or is_bed else BlockRegistry.WATER_ID
			for y: int in range(water_y + 1, ground):
				if plan.blocks.get(Vector3i(column.x, y, column.y)) != BlockRegistry.WATER_ID:
					plan.blocks[Vector3i(column.x, y, column.y)] = BlockRegistry.AIR_ID

## Columns from the spring down the steepest way, one step at a time, staying within reach.
func _follow_slope(spring: Vector2i, shape: TerrainShape) -> Array[Vector2i]:
	var path: Array[Vector2i] = [spring]
	var heading: Vector2i = Vector2i.ZERO
	for step: int in reach * 2:
		var here: Vector2i = path[-1]
		var best: Vector2i = here
		var best_height: float = INF
		for direction: Vector2i in [Vector2i.LEFT, Vector2i.RIGHT, Vector2i.UP, Vector2i.DOWN]:
			var next: Vector2i = here + direction
			if direction == -heading or path.has(next) or (next - spring).length() > reach - 6:
				continue
			# Looks a few blocks ahead, because the ground comes in flat steps.
			var ahead: Vector2i = here + direction * 4
			var height: float = shape.get_surface_height(ahead.x, ahead.y) + shape.get_surface_height(next.x, next.y) * 0.5
			if height < best_height:
				best_height = height
				best = next
		if best == here:
			break
		heading = best - here
		path.append(best)
	return path
