@tool
class_name RuinedHouse extends Landmark
## Four crumbling walls around what's left of a plank floor.

const STONE_BRICKS: BlockType = preload("res://blocks/data/stone_bricks.tres")
const MOSSY_BRICKS: BlockType = preload("res://blocks/data/mossy_stone_bricks.tres")
const PLANKS: BlockType = preload("res://blocks/data/planks.tres")

@export var wall_height: int = 5

func draw(plan: LandmarkPlan, rng: RandomNumberGenerator, shape: TerrainShape) -> void:
	draw_house(plan, Vector3i.ZERO, wall_height, rng, shape)

## center: in the middle of the floor, one block above it.
static func draw_house(plan: LandmarkPlan, center: Vector3i, wall_height: int, rng: RandomNumberGenerator, shape: TerrainShape) -> void:
	var half: Vector2i = Vector2i(rng.randi_range(3, 5), rng.randi_range(3, 4))
	plan.put_box(center + Vector3i(-half.x, 0, -half.y), center + Vector3i(half.x, wall_height + 1, half.y), BlockRegistry.AIR_ID)
	# Walls crumble from one corner to the opposite one.
	var intact_corner: Vector2 = Vector2(half.x if rng.randf() < 0.5 else -half.x, half.y if rng.randf() < 0.5 else -half.y)
	var door_x: int = rng.randi_range(-half.x + 2, half.x - 2)
	for z: int in range(-half.y, half.y + 1):
		for x: int in range(-half.x, half.x + 1):
			var is_corner: bool = absi(x) == half.x and absi(z) == half.y
			var is_wall: bool = absi(x) == half.x or absi(z) == half.y
			plan.put_support(center + Vector3i(x, 0, z), pick_brick(rng), shape)
			if not is_wall:
				if rng.randf() < 0.7:
					plan.put(center + Vector3i(x, -1, z), PLANKS.get_id())
				continue
			var decay: float = Vector2(x, z).distance_to(intact_corner) / (Vector2(half) * 2.0).length()
			var height: int = roundi(wall_height * (1.3 - decay * 0.9) + rng.randf_range(-0.8, 0.8))
			if z == -half.y and x == door_x:
				height = 0
			for y: int in clampi(height, 0, wall_height):
				var is_window: bool = y == 1 and not is_corner and (x + z) % 3 == 0
				if is_corner:
					plan.put(center + Vector3i(x, y, z), BlockRegistry.LOG_ID)
				elif not is_window:
					plan.put(center + Vector3i(x, y, z), pick_brick(rng))

static func pick_brick(rng: RandomNumberGenerator) -> int:
	return (MOSSY_BRICKS if rng.randf() < 0.4 else STONE_BRICKS).get_id()
