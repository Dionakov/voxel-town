@tool
class_name Watchtower extends Landmark
## A round ruined tower with a staircase inside: climb it to see where to go next.

const RADIUS: float = 4.3

@export var min_height: int = 13
@export var max_height: int = 19

func draw(plan: LandmarkPlan, rng: RandomNumberGenerator, shape: TerrainShape) -> void:
	var height: int = rng.randi_range(min_height, max_height)
	var half: int = ceili(RADIUS)
	for z: int in range(-half, half + 1):
		for x: int in range(-half, half + 1):
			var from_center: float = Vector2(x, z).length()
			if from_center > RADIUS:
				continue
			var is_wall: bool = from_center > RADIUS - 1.1
			plan.put_support(Vector3i(x, 0, z), RuinedHouse.pick_brick(rng), shape)
			plan.put(Vector3i(x, -1, z), RuinedHouse.pick_brick(rng))
			for y: int in height + 1:
				var is_window: bool = y % 5 == 3 and (x == 0 or z == 0)
				if is_wall and not is_window:
					plan.put(Vector3i(x, y, z), RuinedHouse.pick_brick(rng))
				elif not is_wall:
					var is_stair: bool = _is_stair(x, z, y)
					plan.put(Vector3i(x, y, z), RuinedHouse.PLANKS.get_id() if is_stair else BlockRegistry.AIR_ID)
			# The parapet has lost most of its blocks.
			if is_wall and rng.randf() < 0.45:
				plan.put(Vector3i(x, height + 1, z), RuinedHouse.pick_brick(rng))
	plan.put_box(Vector3i(0, 0, half - 1), Vector3i(0, 1, half), BlockRegistry.AIR_ID)

## The ring of blocks inside the wall goes up one block every twelfth of a turn.
static func _is_stair(x: int, z: int, y: int) -> bool:
	if x == 0 and z == 0:
		return false
	var step: int = posmod(floori(Vector2(x, z).angle() / TAU * 12.0), 12)
	return Vector2(x, z).length() > 1.2 and posmod(y, 12) == step
