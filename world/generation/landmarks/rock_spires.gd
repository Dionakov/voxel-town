@tool
class_name RockSpires extends Landmark
## Thin towers of layered rock left standing by the wind, each with a wider cap.

@export var spire_count: int = 7
@export var min_height: int = 8
@export var max_height: int = 20

func draw(plan: LandmarkPlan, rng: RandomNumberGenerator, shape: TerrainShape) -> void:
	for spire_index: int in spire_count:
		var spot: Vector2 = Vector2.from_angle(rng.randf() * TAU) * (reach - 3) * sqrt(rng.randf())
		_draw_spire(plan, Vector2i(spot.round()), rng.randi_range(min_height, max_height), rng, shape)

func _draw_spire(plan: LandmarkPlan, foot: Vector2i, height: int, rng: RandomNumberGenerator, shape: TerrainShape) -> void:
	for z: int in range(-2, 3):
		for x: int in range(-2, 3):
			var column: Vector2i = foot + Vector2i(x, z)
			var ground: int = shape.get_surface_height(plan.origin.x + column.x, plan.origin.z + column.y) - plan.origin.y
			for y: int in range(ground, height + 1):
				var progress: float = y / float(height)
				var radius: float = lerpf(2.6, 1.0, minf(progress * 1.4, 1.0)) if progress < 0.88 else 1.9
				if Vector2(x, z).length() + rng.randf() * 0.35 <= radius:
					var world_y: int = plan.origin.y + y
					plan.put(Vector3i(column.x, y, column.y), BlockRegistry.get_by_key(StrataBiome.STRATA[posmod(world_y - StrataBiome.LOWEST_STRATUM, StrataBiome.STRATA.size())]).id)
