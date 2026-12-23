@tool
class_name GatePath extends Landmark
## A paved path under a row of red gates, up to a glowing stone.

const GATE: BlockType = preload("res://blocks/data/red_rock.tres")
const SHRINE_LIGHT: BlockType = preload("res://blocks/data/glow_crystal.tres")
const GATE_HALF_WIDTH: int = 3
const GATE_HEIGHT: int = 5
const BLOCKS_BETWEEN_GATES: int = 6

func draw(plan: LandmarkPlan, rng: RandomNumberGenerator, shape: TerrainShape) -> void:
	var is_along_x: bool = rng.randf() < 0.5
	var last: int = reach - 3
	for along: int in range(-last, last + 1):
		for across: int in range(-1, 2):
			var stone: Vector3i = _on_ground(plan, shape, is_along_x, along, across)
			plan.put(stone + Vector3i.DOWN, RuinedHouse.pick_brick(rng))
			plan.put(stone, BlockRegistry.AIR_ID)
		if along < last - 2 and posmod(along + last, BLOCKS_BETWEEN_GATES) == 0:
			_draw_gate(plan, shape, is_along_x, along)
	_draw_shrine(plan, _on_ground(plan, shape, is_along_x, last, 0), rng)

func _draw_gate(plan: LandmarkPlan, shape: TerrainShape, is_along_x: bool, along: int) -> void:
	var top: int = _on_ground(plan, shape, is_along_x, along, 0).y + GATE_HEIGHT
	for across: int in range(-GATE_HALF_WIDTH - 1, GATE_HALF_WIDTH + 2):
		var foot: Vector3i = _on_ground(plan, shape, is_along_x, along, across)
		plan.put(Vector3i(foot.x, top, foot.z), GATE.get_id())
		if absi(across) <= GATE_HALF_WIDTH:
			plan.put(Vector3i(foot.x, top - 2, foot.z), GATE.get_id())
		if absi(across) == GATE_HALF_WIDTH:
			plan.put_box(foot, Vector3i(foot.x, top, foot.z), GATE.get_id())

func _draw_shrine(plan: LandmarkPlan, center: Vector3i, rng: RandomNumberGenerator) -> void:
	for x: int in range(-2, 3):
		for z: int in range(-2, 3):
			plan.put_box(center + Vector3i(x, -2, z), center + Vector3i(x, -1, z), RuinedHouse.pick_brick(rng))
	plan.put_box(center, center + Vector3i.UP, BlockRegistry.STONE_ID)
	plan.put(center + Vector3i.UP * 2, SHRINE_LIGHT.get_id())

func _on_ground(plan: LandmarkPlan, shape: TerrainShape, is_along_x: bool, along: int, across: int) -> Vector3i:
	var column: Vector2i = Vector2i(along, across) if is_along_x else Vector2i(across, along)
	return Vector3i(column.x, shape.get_surface_height(plan.origin.x + column.x, plan.origin.z + column.y) - plan.origin.y, column.y)
