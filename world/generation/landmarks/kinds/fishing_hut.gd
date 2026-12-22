@tool
class_name FishingHut extends Landmark
## A small wooden hut on a frozen lake, with a hole in the ice beside it.

const PLANKS: BlockType = preload("res://blocks/data/planks.tres")
const ROOF: BlockType = preload("res://blocks/data/snow.tres")
const HALF_WIDTH: int = 2
const WALL_HEIGHT: int = 3
const HOLE_DISTANCE: int = 4
const WATER_AROUND: int = 6

func stands_in_water() -> bool:
	return true

func fits(column: Vector2i, shape: TerrainShape) -> bool:
	for step: int in 8:
		var edge: Vector2i = column + Vector2i((Vector2.from_angle(step * TAU / 8.0) * WATER_AROUND).round())
		if not shape.get_biome(edge.x, edge.y).is_frozen or shape.get_surface_height(edge.x, edge.y) >= RiverCarver.WATER_LEVEL:
			return false
	return true

func draw(plan: LandmarkPlan, _rng: RandomNumberGenerator, _shape: TerrainShape) -> void:
	var on_ice: int = RiverCarver.WATER_LEVEL - plan.origin.y
	for x: int in range(-HALF_WIDTH, HALF_WIDTH + 1):
		for z: int in range(-HALF_WIDTH, HALF_WIDTH + 1):
			var is_corner: bool = absi(x) == HALF_WIDTH and absi(z) == HALF_WIDTH
			var is_wall: bool = absi(x) == HALF_WIDTH or absi(z) == HALF_WIDTH
			plan.put(Vector3i(x, on_ice - 1, z), PLANKS.get_id())
			for y: int in WALL_HEIGHT:
				var is_door: bool = z == HALF_WIDTH and x == 0 and y < 2
				var is_window: bool = z == 0 and y == 1
				if is_corner:
					plan.put(Vector3i(x, on_ice + y, z), BlockRegistry.LOG_ID)
				elif is_wall and not is_door and not is_window:
					plan.put(Vector3i(x, on_ice + y, z), PLANKS.get_id())
	for layer: int in HALF_WIDTH + 1:
		var half: int = HALF_WIDTH + 1 - layer
		plan.put_box(Vector3i(-half, on_ice + WALL_HEIGHT + layer, -HALF_WIDTH), Vector3i(half, on_ice + WALL_HEIGHT + layer, HALF_WIDTH), ROOF.get_id())
	plan.put(Vector3i(0, on_ice - 1, HOLE_DISTANCE), BlockRegistry.WATER_ID)
	plan.put_box(Vector3i(1, on_ice, HOLE_DISTANCE), Vector3i(1, on_ice + 1, HOLE_DISTANCE), BlockRegistry.LOG_ID)
