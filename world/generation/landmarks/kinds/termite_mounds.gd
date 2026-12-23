@tool
class_name TermiteMounds extends Landmark
## Pointed towers of hard earth, taller than a house.

const EARTH: BlockType = preload("res://blocks/data/terracotta.tres")

@export var mound_count: int = 6
@export var min_height: int = 3
@export var max_height: int = 9

func draw(plan: LandmarkPlan, rng: RandomNumberGenerator, shape: TerrainShape) -> void:
	for mound_index: int in mound_count:
		var spot: Vector2 = Vector2.from_angle((mound_index + rng.randf() * 0.6) * TAU / mound_count) * rng.randf_range(2.0, reach - 3.0)
		_draw_mound(plan, Vector2i(spot.round()), rng.randi_range(min_height, max_height), rng, shape)

func _draw_mound(plan: LandmarkPlan, foot: Vector2i, height: int, rng: RandomNumberGenerator, shape: TerrainShape) -> void:
	for x: int in range(-2, 3):
		for z: int in range(-2, 3):
			var column: Vector2i = foot + Vector2i(x, z)
			var ground: int = shape.get_surface_height(plan.origin.x + column.x, plan.origin.z + column.y) - plan.origin.y
			var from_middle: float = Vector2(x, z).length()
			var top: int = roundi(height * (1.0 - from_middle / 2.4) + rng.randf_range(-0.7, 0.7))
			if top > 0:
				plan.put_box(Vector3i(column.x, ground, column.y), Vector3i(column.x, ground + top - 1, column.y), EARTH.get_id())
