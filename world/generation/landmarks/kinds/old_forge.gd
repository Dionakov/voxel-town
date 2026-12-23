@tool
class_name OldForge extends Landmark
## A roofless workshop whose furnace still burns, under a tall chimney.

const BRICKS: BlockType = preload("res://blocks/data/stone_bricks.tres")
const FIRE: BlockType = preload("res://blocks/data/magma.tres")
const HALF_WIDTH: int = 4
const WALL_HEIGHT: int = 3
const CHIMNEY_HEIGHT: int = 11

func draw(plan: LandmarkPlan, rng: RandomNumberGenerator, shape: TerrainShape) -> void:
	plan.put_box(Vector3i(-HALF_WIDTH, 0, -HALF_WIDTH), Vector3i(HALF_WIDTH, CHIMNEY_HEIGHT, HALF_WIDTH), BlockRegistry.AIR_ID)
	for x: int in range(-HALF_WIDTH, HALF_WIDTH + 1):
		for z: int in range(-HALF_WIDTH, HALF_WIDTH + 1):
			plan.put_support(Vector3i(x, 0, z), BRICKS.get_id(), shape)
			plan.put(Vector3i(x, -1, z), BRICKS.get_id())
			var is_wall: bool = absi(x) == HALF_WIDTH or absi(z) == HALF_WIDTH
			var is_door: bool = z == HALF_WIDTH and absi(x) <= 1
			if is_wall and not is_door:
				for y: int in rng.randi_range(1, WALL_HEIGHT):
					plan.put(Vector3i(x, y, z), RuinedHouse.pick_brick(rng))
				plan.put(Vector3i(x, 0, z), RuinedHouse.pick_brick(rng))
	_draw_furnace(plan, Vector3i(0, 0, -HALF_WIDTH + 1))

func _draw_furnace(plan: LandmarkPlan, middle: Vector3i) -> void:
	plan.put_box(middle + Vector3i(-1, 0, -1), middle + Vector3i(1, CHIMNEY_HEIGHT, 1), BRICKS.get_id())
	plan.put_box(middle + Vector3i(0, 1, 0), middle + Vector3i(0, CHIMNEY_HEIGHT, 0), BlockRegistry.AIR_ID)
	plan.put(middle, FIRE.get_id())
	plan.put_box(middle + Vector3i(0, 0, 1), middle + Vector3i(0, 1, 1), BlockRegistry.AIR_ID)
