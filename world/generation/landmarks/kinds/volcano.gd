@tool
class_name Volcano extends Landmark
## A cone with a pool of magma in its crater and a few streams down its sides.

const BASALT: BlockType = preload("res://blocks/data/basalt.tres")
const MAGMA: BlockType = preload("res://blocks/data/magma.tres")

@export var min_height: int = 22
@export var max_height: int = 30
@export var crater_radius: int = 5
@export var crater_depth: int = 5
@export var stream_count: int = 3

func draw(plan: LandmarkPlan, rng: RandomNumberGenerator, shape: TerrainShape) -> void:
	var rim_height: int = rng.randi_range(min_height, max_height)
	var first_stream_angle: float = rng.randf() * TAU
	for z: int in range(-reach, reach + 1):
		for x: int in range(-reach, reach + 1):
			var from_center: float = Vector2(x, z).length() + rng.randf_range(-0.4, 0.4)
			if from_center > reach:
				continue
			var is_crater: bool = from_center <= crater_radius
			var down_the_side: float = clampf(inverse_lerp(crater_radius, reach, from_center), 0.0, 1.0)
			var top: int = rim_height - crater_depth if is_crater else roundi(rim_height * pow(1.0 - down_the_side, 1.4))
			var top_block: Vector3i = Vector3i(x, top, z)
			plan.put_support(top_block, BASALT.get_id(), shape)
			if plan.blocks.has(plan.origin + top_block + Vector3i.DOWN) and (is_crater or _is_in_stream(x, z, first_stream_angle)):
				plan.put(top_block + Vector3i.DOWN, MAGMA.get_id())

func _is_in_stream(x: int, z: int, first_angle: float) -> bool:
	var stream_gap: float = TAU / stream_count
	var angle: float = Vector2(x, z).angle() + sin(Vector2(x, z).length() * 0.4) * 0.15
	var angle_to_stream: float = absf(wrapf(angle - first_angle, -stream_gap / 2.0, stream_gap / 2.0))
	return angle_to_stream * Vector2(x, z).length() < 1.0
