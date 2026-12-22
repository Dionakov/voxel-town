@tool
class_name GiantTree extends Landmark
## A tree several times taller than the others, visible from far away.

@export var species: TreeSpecies
@export var min_height: int = 17
@export var max_height: int = 22
@export var canopy_radius: int = 7

func draw(plan: LandmarkPlan, rng: RandomNumberGenerator, shape: TerrainShape) -> void:
	var height: int = rng.randi_range(min_height, max_height)
	var log_id: int = species.log_block.id
	for z: int in range(-1, 2):
		for x: int in range(-1, 2):
			plan.put_support(Vector3i(x, 0, z), log_id, shape)
			plan.put_box(Vector3i(x, 0, z), Vector3i(x, height, z), log_id)
	# Roots.
	for direction: Vector3i in [Vector3i.LEFT, Vector3i.RIGHT, Vector3i.FORWARD, Vector3i.BACK]:
		for y: int in rng.randi_range(1, 3):
			plan.put(direction * 2 + Vector3i(0, y, 0), log_id)
		plan.put_support(direction * 2 + Vector3i.UP, log_id, shape)
		plan.put_support(direction * 3 + Vector3i.UP, log_id, shape)
	_draw_leaf_ball(plan, Vector3i(0, height, 0), canopy_radius, rng)
	for branch_index: int in 5:
		var angle: float = (branch_index + rng.randf()) * TAU / 5.0
		var tip: Vector3 = Vector3(cos(angle) * canopy_radius, 0.0, sin(angle) * canopy_radius)
		var from: Vector3 = Vector3(0, height - rng.randi_range(4, 8), 0)
		var to: Vector3i = Vector3i((from + tip + Vector3(0, 3, 0)).round())
		for step: int in canopy_radius + 1:
			plan.put(Vector3i(from.lerp(Vector3(to), step / float(canopy_radius)).round()), log_id)
		@warning_ignore("integer_division")
		_draw_leaf_ball(plan, to, canopy_radius / 2, rng)

func _draw_leaf_ball(plan: LandmarkPlan, center: Vector3i, radius: int, rng: RandomNumberGenerator) -> void:
	for y: int in range(-radius, radius + 1):
		for z: int in range(-radius, radius + 1):
			for x: int in range(-radius, radius + 1):
				# Flatter than a ball, with a ragged edge.
				var from_center: float = Vector3(x, y * 1.7, z).length() + rng.randf() * 1.2
				var block: Vector3i = plan.origin + center + Vector3i(x, y, z)
				if from_center <= radius and not plan.blocks.has(block):
					plan.blocks[block] = species.leaves_block.id
