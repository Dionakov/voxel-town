@tool
class_name StepPyramid extends Landmark
## A stepped pyramid with a doorway on each side, leading to a room lit by a glowing crystal.

const CRYSTAL: BlockType = preload("res://blocks/data/glow_crystal.tres")
const ROOM_HALF: int = 2
const ROOM_HEIGHT: int = 4

@export var walls: BlockType
@export var worn_walls: BlockType
## How many of the wall blocks are worn, and how many of the outer ones are missing.
@export_range(0.0, 1.0) var wear: float = 0.35
@export var step_count: int = 6
@export var step_height: int = 2

func draw(plan: LandmarkPlan, rng: RandomNumberGenerator, shape: TerrainShape) -> void:
	for step: int in step_count:
		var half: int = (step_count - step) * 2
		for z: int in range(-half, half + 1):
			for x: int in range(-half, half + 1):
				if step == 0:
					plan.put_support(Vector3i(x, 0, z), _pick_wall(rng), shape)
				var is_outer: bool = maxi(absi(x), absi(z)) == half
				for y: int in range(step * step_height, (step + 1) * step_height):
					var has_crumbled: bool = is_outer and y == (step + 1) * step_height - 1 and rng.randf() < wear * 0.4
					plan.put(Vector3i(x, y, z), BlockRegistry.AIR_ID if has_crumbled else _pick_wall(rng))
	plan.put_box(Vector3i(-ROOM_HALF, 0, -ROOM_HALF), Vector3i(ROOM_HALF, ROOM_HEIGHT - 1, ROOM_HALF), BlockRegistry.AIR_ID)
	var half_base: int = step_count * 2
	plan.put_box(Vector3i(-half_base, 0, 0), Vector3i(half_base, 2, 0), BlockRegistry.AIR_ID)
	plan.put_box(Vector3i(0, 0, -half_base), Vector3i(0, 2, half_base), BlockRegistry.AIR_ID)
	plan.put(Vector3i.ZERO, walls.get_id())
	plan.put(Vector3i.UP, CRYSTAL.get_id())
	for corner: Vector2i in [Vector2i(-1, -1), Vector2i(1, -1), Vector2i(-1, 1), Vector2i(1, 1)]:
		plan.put(Vector3i(corner.x * ROOM_HALF, ROOM_HEIGHT - 1, corner.y * ROOM_HALF), CRYSTAL.get_id())

func _pick_wall(rng: RandomNumberGenerator) -> int:
	return (worn_walls if rng.randf() < wear else walls).get_id()
