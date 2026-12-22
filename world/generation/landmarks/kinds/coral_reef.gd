@tool
class_name CoralReef extends LakeLandmark
## A colorful garden on the bed of warm water.

const CORALS: Array[BlockType] = [
	preload("res://blocks/data/coral_red.tres"),
	preload("res://blocks/data/coral_blue.tres"),
	preload("res://blocks/data/coral_orange.tres"),
]

@export var coral_count: int = 34

func draw(plan: LandmarkPlan, rng: RandomNumberGenerator, shape: TerrainShape) -> void:
	for coral_index: int in coral_count:
		var spot: Vector2i = Vector2i((Vector2.from_angle(rng.randf() * TAU) * (reach - 2) * sqrt(rng.randf())).round())
		var bed: int = shape.get_surface_height(plan.origin.x + spot.x, plan.origin.z + spot.y)
		# The top block of water stays free, for swimmers.
		var room: int = RiverCarver.WATER_LEVEL - 1 - bed
		if room >= 1:
			_draw_coral(plan, Vector3i(spot.x, bed - plan.origin.y, spot.y), rng.randi_range(1, room), rng)

## A trunk with short arms, or a round clump.
func _draw_coral(plan: LandmarkPlan, foot: Vector3i, height: int, rng: RandomNumberGenerator) -> void:
	var coral_id: int = CORALS[rng.randi_range(0, CORALS.size() - 1)].get_id()
	plan.put_box(foot, foot + Vector3i.UP * (height - 1), coral_id)
	for direction: Vector3i in [Vector3i.LEFT, Vector3i.RIGHT, Vector3i.FORWARD, Vector3i.BACK]:
		if rng.randf() < 0.5:
			plan.put(foot + direction + Vector3i.UP * rng.randi_range(0, height - 1), coral_id)
