@tool
class_name Shipwreck extends Landmark
## A wooden ship sunk in a lake, its mast still above the water.

const HALF_LENGTH: int = 9
const HALF_WIDTH: float = 3.4
const HULL_HEIGHT: int = 4

func stands_in_water() -> bool:
	return true

func fits(column: Vector2i, shape: TerrainShape) -> bool:
	if shape.get_biome(column.x, column.y).is_frozen:
		return false
	for step: int in 8:
		var edge: Vector2i = column + Vector2i((Vector2.from_angle(step * TAU / 8.0) * (HALF_LENGTH + 4)).round())
		if shape.get_surface_height(edge.x, edge.y) >= RiverCarver.WATER_LEVEL - 1:
			return false
	return true

func draw(plan: LandmarkPlan, rng: RandomNumberGenerator, _shape: TerrainShape) -> void:
	var is_along_x: bool = rng.randf() < 0.5
	var planks: int = RuinedHouse.PLANKS.get_id()
	for along: int in range(-HALF_LENGTH, HALF_LENGTH + 1):
		# Pointed at the bow, blunt at the stern.
		var bow: float = clampf(along / float(HALF_LENGTH), 0.0, 1.0)
		var half_width: int = roundi(HALF_WIDTH * sqrt(1.0 - bow * bow))
		for side: int in range(-half_width, half_width + 1):
			var is_hull: bool = absi(side) == half_width or along == -HALF_LENGTH
			for y: int in HULL_HEIGHT + 1:
				if (y == 0 or is_hull) and rng.randf() < 0.88:
					plan.put(_turn(Vector3i(along, y, side), is_along_x), planks)
			if not is_hull and absi(along) > 4 and rng.randf() < 0.7:
				plan.put(_turn(Vector3i(along, HULL_HEIGHT - 1, side), is_along_x), planks)
	var mast_height: int = RiverCarver.WATER_LEVEL - plan.origin.y + rng.randi_range(4, 7)
	plan.put_box(Vector3i(0, 0, 0), Vector3i(0, mast_height, 0), BlockRegistry.LOG_ID)
	for side: int in range(-3, 4):
		plan.put(_turn(Vector3i(0, mast_height, side), is_along_x), BlockRegistry.LOG_ID)

static func _turn(offset: Vector3i, is_along_x: bool) -> Vector3i:
	return offset if is_along_x else Vector3i(offset.z, offset.y, offset.x)
