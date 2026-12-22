@tool
@abstract class_name LakeLandmark extends Landmark
## Stands on the bed of open water.

## Water all around its center, this far.
@export var clear_radius: int = 13

func stands_in_water() -> bool:
	return true

func fits(column: Vector2i, shape: TerrainShape) -> bool:
	if shape.get_biome(column.x, column.y).is_frozen:
		return false
	for step: int in 8:
		var edge: Vector2i = column + Vector2i((Vector2.from_angle(step * TAU / 8.0) * clear_radius).round())
		if shape.get_surface_height(edge.x, edge.y) >= RiverCarver.WATER_LEVEL - 1:
			return false
	return true
