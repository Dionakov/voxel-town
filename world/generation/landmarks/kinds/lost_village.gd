@tool
class_name LostVillage extends Landmark
## Ruined houses around a well, joined by worn paths: a flat place where people once settled.

const PATH: BlockType = preload("res://blocks/data/gravel.tres")

@export var house_count: int = 4
@export var house_distance: float = 14.0
@export var wall_height: int = 4

func draw(plan: LandmarkPlan, rng: RandomNumberGenerator, shape: TerrainShape) -> void:
	var first_angle: float = rng.randf() * TAU
	for house_index: int in house_count:
		var angle: float = first_angle + (house_index + rng.randf_range(-0.12, 0.12)) * TAU / house_count
		var house: Vector2i = Vector2i((Vector2.from_angle(angle) * house_distance).round())
		_draw_path(plan, house, rng, shape)
		RuinedHouse.draw_house(plan, _on_ground(plan, house, shape), wall_height, rng, shape)
	_draw_well(plan, rng, shape)

func _draw_path(plan: LandmarkPlan, to: Vector2i, rng: RandomNumberGenerator, shape: TerrainShape) -> void:
	for step: int in roundi(house_distance):
		var middle: Vector2i = Vector2i((Vector2(to) * step / house_distance).round())
		for side: Vector2i in [Vector2i.ZERO, Vector2i.RIGHT, Vector2i.DOWN]:
			if rng.randf() < 0.75:
				plan.put(_on_ground(plan, middle + side, shape) + Vector3i.DOWN, PATH.get_id())

func _draw_well(plan: LandmarkPlan, rng: RandomNumberGenerator, shape: TerrainShape) -> void:
	for z: int in range(-1, 2):
		for x: int in range(-1, 2):
			if x == 0 and z == 0:
				plan.put_box(Vector3i(0, -4, 0), Vector3i(0, -1, 0), BlockRegistry.WATER_ID)
				continue
			plan.put_box(Vector3i(x, -5, z), Vector3i(x, 0, z), RuinedHouse.pick_brick(rng))
			plan.put_support(Vector3i(x, 0, z), RuinedHouse.pick_brick(rng), shape)
	for x: int in [-1, 1]:
		plan.put_box(Vector3i(x, 1, 0), Vector3i(x, 2, 0), BlockRegistry.LOG_ID)
	plan.put_box(Vector3i(-1, 3, 0), Vector3i(1, 3, 0), RuinedHouse.PLANKS.get_id())

static func _on_ground(plan: LandmarkPlan, column: Vector2i, shape: TerrainShape) -> Vector3i:
	var ground: int = shape.get_surface_height(plan.origin.x + column.x, plan.origin.z + column.y)
	return Vector3i(column.x, ground - plan.origin.y, column.y)
