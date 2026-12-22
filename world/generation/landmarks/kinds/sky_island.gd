@tool
class_name SkyIsland extends Landmark
## A piece of ground that floats high above the rest, with a tree and glowing crystal on it.
## Nothing leads up there: the player has to build the way.

const CRYSTAL: BlockType = preload("res://blocks/data/glow_crystal.tres")

@export var lowest_base: int = 26
@export var highest_base: int = 34
@export var radius: float = 9.0

func draw(plan: LandmarkPlan, rng: RandomNumberGenerator, _shape: TerrainShape) -> void:
	var surface: int = rng.randi_range(lowest_base, highest_base)
	var lobe_angle: float = rng.randf() * TAU
	for z: int in range(-reach, reach + 1):
		for x: int in range(-reach, reach + 1):
			var edge: float = radius + sin(atan2(z, x) * 3.0 + lobe_angle) * 1.6
			var inside: float = 1.0 - Vector2(x, z).length() / edge
			if inside <= 0.0:
				continue
			var depth: int = 2 + roundi(inside * 9.0 + rng.randf_range(-0.8, 0.8))
			for y: int in depth:
				var block_id: int = BlockRegistry.STONE_ID
				if y == 0:
					block_id = BlockRegistry.GRASS_ID
				elif y < 3:
					block_id = BlockRegistry.DIRT_ID
				elif rng.randf() < 0.12:
					block_id = CRYSTAL.get_id()
				plan.put(Vector3i(x, surface - y, z), block_id)
	_draw_tree(plan, Vector3i(rng.randi_range(-3, 3), surface + 1, rng.randi_range(-3, 3)))

static func _draw_tree(plan: LandmarkPlan, foot: Vector3i) -> void:
	for y: int in range(3, 6):
		var half: int = 1 if y == 5 else 2
		plan.put_box(foot + Vector3i(-half, y, -half), foot + Vector3i(half, y, half), BlockRegistry.LEAVES_ID)
	plan.put_box(foot, foot + Vector3i(0, 4, 0), BlockRegistry.LOG_ID)
