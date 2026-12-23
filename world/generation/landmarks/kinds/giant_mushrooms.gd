@tool
class_name GiantMushrooms extends Landmark
## A ring of mushrooms as tall as trees.

const CAP: BlockType = preload("res://blocks/data/mushroom_cap.tres")
const STEM: BlockType = preload("res://blocks/data/mushroom_stem.tres")

@export var min_count: int = 4
@export var max_count: int = 6
@export var min_height: int = 4
@export var max_height: int = 10

func draw(plan: LandmarkPlan, rng: RandomNumberGenerator, shape: TerrainShape) -> void:
	var count: int = rng.randi_range(min_count, max_count)
	for index: int in count:
		var angle: float = (index + rng.randf_range(-0.2, 0.2)) * TAU / count
		var base: Vector2i = Vector2i((Vector2.from_angle(angle) * rng.randf_range(4.5, 8.0)).round())
		_draw_mushroom(plan, base, rng.randi_range(min_height, max_height), shape)

func _draw_mushroom(plan: LandmarkPlan, base: Vector2i, height: int, shape: TerrainShape) -> void:
	var ground: int = shape.get_surface_height(plan.origin.x + base.x, plan.origin.z + base.y) - plan.origin.y
	var top: int = ground + height
	plan.put_box(Vector3i(base.x, ground, base.y), Vector3i(base.x, top - 1, base.y), STEM.get_id())
	@warning_ignore("integer_division")
	var cap_radius: int = 2 + height / 5
	for z: int in range(-cap_radius, cap_radius + 1):
		for x: int in range(-cap_radius, cap_radius + 1):
			var from_stem: float = Vector2(x, z).length()
			if from_stem > cap_radius + 0.3:
				continue
			var is_rim: bool = from_stem > cap_radius - 0.8
			plan.put(Vector3i(base.x + x, top - 1 if is_rim else top, base.y + z), CAP.get_id())
