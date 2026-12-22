@tool
class_name StoneCircle extends Landmark
## A ring of standing stones, some fallen, some still joined by a lintel.

const STONE: BlockType = preload("res://blocks/data/stone.tres")
const ALTAR: BlockType = preload("res://blocks/data/mossy_stone_bricks.tres")

@export var radius: float = 7.0
@export var stone_count: int = 9

func draw(plan: LandmarkPlan, rng: RandomNumberGenerator, shape: TerrainShape) -> void:
	var previous_top: Vector3i = Vector3i.ZERO
	var was_standing: bool = false
	for stone_index: int in stone_count + 1:
		var angle: float = stone_index * TAU / stone_count
		var foot: Vector3i = Vector3i(roundi(cos(angle) * radius), 0, roundi(sin(angle) * radius))
		var is_standing: bool = rng.randf() < 0.8
		var height: int = 4 if is_standing else rng.randi_range(1, 2)
		plan.put_support(foot, STONE.get_id(), shape)
		for y: int in height:
			plan.put(foot + Vector3i(0, y, 0), STONE.get_id())
		var top: Vector3i = foot + Vector3i(0, 4, 0)
		if is_standing and was_standing and rng.randf() < 0.6:
			_draw_lintel(plan, previous_top, top)
		previous_top = top
		was_standing = is_standing
	plan.put_box(Vector3i(-1, -1, -1), Vector3i(1, -1, 1), ALTAR.get_id())
	plan.put(Vector3i.ZERO, ALTAR.get_id())

static func _draw_lintel(plan: LandmarkPlan, from: Vector3i, to: Vector3i) -> void:
	var steps: int = maxi(absi(to.x - from.x), absi(to.z - from.z))
	for step: int in steps + 1:
		var offset: Vector3 = Vector3(from).lerp(Vector3(to), step / float(steps))
		plan.put(Vector3i(offset.round()), STONE.get_id())
