@tool
class_name RockArch extends Landmark
## A natural bridge of rock, wide enough to walk under.

@export var rock: BlockType
@export var half_span: float = 9.0
@export var height: float = 10.0
@export var thickness: float = 2.2

func draw(plan: LandmarkPlan, rng: RandomNumberGenerator, shape: TerrainShape) -> void:
	var direction: Vector2 = Vector2.from_angle(rng.randf() * TAU)
	var sections: int = 28
	for section: int in sections + 1:
		var along: float = section / float(sections) * PI
		var middle: Vector3 = Vector3(direction.x * cos(along) * half_span, sin(along) * height - 1.0, direction.y * cos(along) * half_span)
		# Thicker at the feet.
		var radius: float = thickness * lerpf(1.5, 0.85, sin(along)) + rng.randf_range(-0.3, 0.3)
		_draw_ball(plan, middle, radius, shape)

func _draw_ball(plan: LandmarkPlan, middle: Vector3, radius: float, shape: TerrainShape) -> void:
	var first: Vector3i = Vector3i((middle - Vector3.ONE * radius).ceil())
	var last: Vector3i = Vector3i((middle + Vector3.ONE * radius).floor())
	for z: int in range(first.z, last.z + 1):
		for x: int in range(first.x, last.x + 1):
			for y: int in range(first.y, last.y + 1):
				if Vector3(x, y, z).distance_to(middle) <= radius:
					plan.put(Vector3i(x, y, z), rock.id)
					if y <= 0:
						plan.put_support(Vector3i(x, y, z), rock.id, shape)
