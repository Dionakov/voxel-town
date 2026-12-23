@tool
class_name IceSpikes extends Landmark
## A cluster of leaning ice needles.

@export var spike_count: int = 9
@export var max_height: int = 16

func draw(plan: LandmarkPlan, rng: RandomNumberGenerator, shape: TerrainShape) -> void:
	for spike_index: int in spike_count:
		var from_center: float = 0.0 if spike_index == 0 else rng.randf_range(3.0, reach - 4.0)
		var foot: Vector2 = Vector2.from_angle(rng.randf() * TAU) * from_center
		var height: float = max_height * (1.0 - from_center / reach) * rng.randf_range(0.7, 1.0) + 2.0
		var lean: Vector2 = Vector2.from_angle(rng.randf() * TAU) * 0.15
		var base_radius: float = height / 7.0 + 0.4
		for y: int in ceili(height):
			var radius: float = base_radius * (1.0 - y / height)
			var middle: Vector2 = foot + lean * y
			for z: int in range(floori(middle.y - radius), ceili(middle.y + radius) + 1):
				for x: int in range(floori(middle.x - radius), ceili(middle.x + radius) + 1):
					if Vector2(x, z).distance_to(middle) <= maxf(radius, 0.6):
						if y == 0:
							plan.put_support(Vector3i(x, 0, z), BlockRegistry.ICE_ID, shape)
						plan.put(Vector3i(x, y, z), BlockRegistry.ICE_ID)
