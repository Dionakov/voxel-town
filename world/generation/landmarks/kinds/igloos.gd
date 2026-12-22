@tool
class_name Igloos extends Landmark
## A small camp of snow houses around a frozen fire pit.

const SNOW: BlockType = preload("res://blocks/data/snow.tres")
const RADIUS: float = 3.4

@export var igloo_count: int = 3

func draw(plan: LandmarkPlan, rng: RandomNumberGenerator, shape: TerrainShape) -> void:
	var first_angle: float = rng.randf() * TAU
	for igloo_index: int in igloo_count:
		var direction: Vector2 = Vector2.from_angle(first_angle + igloo_index * TAU / igloo_count)
		_draw_igloo(plan, Vector2i((direction * (reach - 4)).round()), shape)
	for x: int in range(-1, 2):
		for z: int in range(-1, 2):
			var is_pit: bool = x == 0 and z == 0
			plan.put(Vector3i(x, -1, z), BlockRegistry.STONE_ID)
			plan.put(Vector3i(x, 0, z), BlockRegistry.LOG_ID if is_pit else BlockRegistry.AIR_ID)

func _draw_igloo(plan: LandmarkPlan, center: Vector2i, shape: TerrainShape) -> void:
	var ground: int = shape.get_surface_height(plan.origin.x + center.x, plan.origin.z + center.y) - plan.origin.y
	var half: int = ceili(RADIUS)
	for z: int in range(-half, half + 1):
		for x: int in range(-half, half + 1):
			for y: int in half + 1:
				var from_center: float = Vector3(x, y, z).length()
				if from_center > RADIUS:
					continue
				var is_wall: bool = from_center > RADIUS - 1.1
				var spot: Vector3i = Vector3i(center.x + x, ground + y, center.y + z)
				plan.put(spot, SNOW.get_id() if is_wall else BlockRegistry.AIR_ID)
				if y == 0:
					plan.put_support(spot, SNOW.get_id(), shape)
	# The door looks at the fire pit, along the longer axis.
	var to_pit: Vector2i = -center
	var door: Vector2i = Vector2i(signi(to_pit.x), 0) if absi(to_pit.x) > absi(to_pit.y) else Vector2i(0, signi(to_pit.y))
	for distance: int in range(2, half + 1):
		var spot: Vector2i = center + door * distance
		plan.put_box(Vector3i(spot.x, ground, spot.y), Vector3i(spot.x, ground + 1, spot.y), BlockRegistry.AIR_ID)
