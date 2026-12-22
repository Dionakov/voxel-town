@tool
class_name Windmill extends Landmark
## A round stone tower whose sails no longer turn.

const PLANKS: BlockType = preload("res://blocks/data/planks.tres")
const ROOF: BlockType = preload("res://blocks/data/red_rock.tres")
const TOWER_RADIUS: float = 3.6
const HEIGHT: int = 11
const SAIL_LENGTH: int = 7
const LOST_SAIL_CHANCE: float = 0.3

func draw(plan: LandmarkPlan, rng: RandomNumberGenerator, shape: TerrainShape) -> void:
	for x: int in range(-4, 5):
		for z: int in range(-4, 5):
			var from_center: float = Vector2(x, z).length()
			# Narrower towards the top.
			for y: int in HEIGHT:
				var radius: float = TOWER_RADIUS - y * 0.1
				if from_center > radius:
					continue
				var is_door: bool = z > 0 and x == 0 and y < 2
				var is_window: bool = y % 4 == 3 and x * z == 0
				var is_wall: bool = from_center > radius - 1.1 and not is_door and not is_window
				plan.put(Vector3i(x, y, z), RuinedHouse.pick_brick(rng) if is_wall else BlockRegistry.AIR_ID)
			if from_center <= TOWER_RADIUS:
				plan.put_support(Vector3i(x, 0, z), PLANKS.get_id(), shape)
			for layer: int in 4:
				if from_center <= TOWER_RADIUS - layer:
					plan.put(Vector3i(x, HEIGHT + layer, z), ROOF.get_id())
	_draw_sails(plan, Vector3i(0, HEIGHT - 2, 5), rng)

func _draw_sails(plan: LandmarkPlan, hub: Vector3i, rng: RandomNumberGenerator) -> void:
	for z: int in range(2, hub.z + 1):
		plan.put(Vector3i(0, hub.y, z), BlockRegistry.LOG_ID)
	for turn: int in 4:
		var outwards: Vector2i = [Vector2i(1, 1), Vector2i(-1, 1), Vector2i(-1, -1), Vector2i(1, -1)][turn]
		var length: int = SAIL_LENGTH if rng.randf() > LOST_SAIL_CHANCE else rng.randi_range(1, 4)
		for step: int in range(1, length + 1):
			var beam: Vector3i = hub + Vector3i(outwards.x * step, outwards.y * step, 0)
			if beam.y < 1:
				break
			plan.put(beam, BlockRegistry.LOG_ID)
			if step > 1:
				plan.put(beam + Vector3i(0, -outwards.x, 0), PLANKS.get_id())
