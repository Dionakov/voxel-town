@tool
class_name OvergrownFarm extends Landmark
## Rows of wheat gone wild on both sides of a water channel, inside a broken fence.

const WHEAT: BlockType = preload("res://blocks/data/wild_wheat.tres")
const PLANKS: BlockType = preload("res://blocks/data/planks.tres")

@export var half_length: int = 7
@export var half_width: int = 5

func draw(plan: LandmarkPlan, rng: RandomNumberGenerator, shape: TerrainShape) -> void:
	plan.put_box(Vector3i(-half_length, 0, -half_width), Vector3i(half_length, 4, half_width), BlockRegistry.AIR_ID)
	for z: int in range(-half_width, half_width + 1):
		for x: int in range(-half_length, half_length + 1):
			plan.put_support(Vector3i(x, 0, z), BlockRegistry.DIRT_ID, shape)
			var is_post: bool = absi(x) == half_length and absi(z) == half_width
			if absi(x) == half_length or absi(z) == half_width:
				_draw_fence(plan, Vector3i(x, 0, z), is_post or (x + z) % 4 == 0, rng)
				continue
			var is_channel: bool = z == 0
			plan.put(Vector3i(x, -1, z), BlockRegistry.WATER_ID if is_channel else BlockRegistry.DIRT_ID)
			plan.put(Vector3i(x, -2, z), BlockRegistry.DIRT_ID)
			if not is_channel and rng.randf() < 0.8:
				plan.put(Vector3i(x, 0, z), WHEAT.get_id())

static func _draw_fence(plan: LandmarkPlan, foot: Vector3i, is_post: bool, rng: RandomNumberGenerator) -> void:
	plan.put(foot + Vector3i.DOWN, BlockRegistry.GRASS_ID)
	if is_post:
		plan.put(foot, BlockRegistry.LOG_ID)
	elif rng.randf() < 0.7:
		plan.put(foot, PLANKS.get_id())
