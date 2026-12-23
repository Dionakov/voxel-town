@tool
class_name StiltHuts extends Landmark
## Wooden huts above the mud, joined by a boardwalk.

const PLANKS: BlockType = preload("res://blocks/data/planks.tres")
const ROOF: BlockType = preload("res://blocks/data/dry_grass.tres")
const FLOOR_Y: int = 3
const HUT_HALF_WIDTH: int = 2
const WALL_HEIGHT: int = 3
const LOST_PLANK_CHANCE: float = 0.08

func draw(plan: LandmarkPlan, rng: RandomNumberGenerator, shape: TerrainShape) -> void:
	var last: int = reach - HUT_HALF_WIDTH - 2
	for x: int in range(-last, last + 1):
		for z: int in range(-1, 2):
			if rng.randf() > LOST_PLANK_CHANCE:
				plan.put(Vector3i(x, FLOOR_Y, z), PLANKS.get_id())
			if absi(z) == 1 and posmod(x, 4) == 0:
				plan.put_support(Vector3i(x, FLOOR_Y, z), BlockRegistry.LOG_ID, shape)
	_draw_steps(plan, shape)
	_draw_hut(plan, Vector2i(-last + 2, -HUT_HALF_WIDTH - 2), 1, rng, shape)
	_draw_hut(plan, Vector2i(last - 2, HUT_HALF_WIDTH + 2), -1, rng, shape)

## From the middle of the boardwalk down to the ground.
func _draw_steps(plan: LandmarkPlan, shape: TerrainShape) -> void:
	for step: int in range(1, FLOOR_Y + 4):
		for x: int in range(-1, 1):
			plan.put_support(Vector3i(x, FLOOR_Y - step + 1, 1 + step), PLANKS.get_id(), shape)

func _draw_hut(plan: LandmarkPlan, center: Vector2i, door_side: int, rng: RandomNumberGenerator, shape: TerrainShape) -> void:
	for x: int in range(-HUT_HALF_WIDTH, HUT_HALF_WIDTH + 1):
		for z: int in range(-HUT_HALF_WIDTH, HUT_HALF_WIDTH + 1):
			var floor_spot: Vector3i = Vector3i(center.x + x, FLOOR_Y, center.y + z)
			plan.put(floor_spot, PLANKS.get_id())
			var is_corner: bool = absi(x) == HUT_HALF_WIDTH and absi(z) == HUT_HALF_WIDTH
			var is_wall: bool = absi(x) == HUT_HALF_WIDTH or absi(z) == HUT_HALF_WIDTH
			var is_door: bool = x == 0 and z == HUT_HALF_WIDTH * door_side
			if is_corner:
				plan.put_support(floor_spot, BlockRegistry.LOG_ID, shape)
			for y: int in range(1, WALL_HEIGHT + 1):
				var is_window: bool = y == 2 and x * z == 0
				if is_corner:
					plan.put(floor_spot + Vector3i.UP * y, BlockRegistry.LOG_ID)
				elif is_wall and not is_window and not (is_door and y < WALL_HEIGHT) and rng.randf() > LOST_PLANK_CHANCE:
					plan.put(floor_spot + Vector3i.UP * y, PLANKS.get_id())
	for layer: int in HUT_HALF_WIDTH + 2:
		var half: int = HUT_HALF_WIDTH + 1 - layer
		plan.put_box(
			Vector3i(center.x - HUT_HALF_WIDTH - 1, FLOOR_Y + WALL_HEIGHT + 1 + layer, center.y - half),
			Vector3i(center.x + HUT_HALF_WIDTH + 1, FLOOR_Y + WALL_HEIGHT + 1 + layer, center.y + half), ROOF.get_id())
