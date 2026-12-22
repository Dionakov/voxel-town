@tool
class_name Sinkhole extends Landmark
## A deep round hole with a pool at the bottom. A ledge winds down along its wall.

const POOL_DEPTH: int = 3
const LEDGE_WIDTH: float = 2.2

@export var radius: float = 9.0
@export var min_depth: int = 16
@export var max_depth: int = 26
## Hangs from the edge.
@export var vines: BlockType
@export var wall: BlockType

func draw(plan: LandmarkPlan, rng: RandomNumberGenerator, shape: TerrainShape) -> void:
	var depth: int = rng.randi_range(min_depth, max_depth)
	var first_angle: float = rng.randf() * TAU
	for z: int in range(-reach, reach + 1):
		for x: int in range(-reach, reach + 1):
			var from_center: float = Vector2(x, z).length()
			if from_center > radius + 1.0:
				continue
			var ground: int = shape.get_surface_height(plan.origin.x + x, plan.origin.z + z) - plan.origin.y
			if from_center > radius:
				plan.put_box(Vector3i(x, -depth - POOL_DEPTH, z), Vector3i(x, ground - 4, z), wall.get_id())
				continue
			plan.put_box(Vector3i(x, -depth, z), Vector3i(x, ground - 1, z), BlockRegistry.AIR_ID)
			plan.put_box(Vector3i(x, -depth - POOL_DEPTH, z), Vector3i(x, -depth - 1, z), BlockRegistry.WATER_ID)
			plan.put(Vector3i(x, -depth - POOL_DEPTH - 1, z), wall.get_id())
			if from_center > radius - LEDGE_WIDTH:
				_draw_ledge(plan, Vector2i(x, z), first_angle, depth, ground)
			if from_center > radius - 1.0 and rng.randf() < 0.3:
				for y: int in rng.randi_range(2, 7):
					var hanging: Vector3i = Vector3i(x, ground - 1 - y, z)
					if plan.blocks[plan.origin + hanging] == BlockRegistry.AIR_ID:
						plan.put(hanging, vines.get_id())

## One block down every 1.5 blocks of walking: a spiral staircase.
func _draw_ledge(plan: LandmarkPlan, column: Vector2i, first_angle: float, depth: int, ground: int) -> void:
	var turn: float = fposmod(Vector2(column).angle() - first_angle, TAU) / TAU
	var blocks_per_turn: int = floori(TAU * (radius - 1.0) / 1.5)
	var step: int = floori(turn * blocks_per_turn)
	while step <= depth:
		var y: int = -1 - step
		if y < ground:
			plan.put(Vector3i(column.x, y, column.y), wall.get_id())
		step += blocks_per_turn
