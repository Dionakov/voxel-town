@tool
class_name RavineBridge extends Landmark
## A wooden bridge that sags across a ravine, with a few planks missing.

const PLANKS: BlockType = preload("res://blocks/data/planks.tres")
const AXES: Array[Vector2i] = [Vector2i.RIGHT, Vector2i.DOWN]
const SEARCH_STEP: int = 4
const LOST_PLANK_CHANCE: float = 0.12
const MAX_SAG: float = 2.0

## How far around the picked spot it looks for a ravine.
@export var search_distance: int = 48
@export var min_depth: int = 9
@export var max_bank_difference: int = 3

class Crossing:
	var axis: Vector2i
	## Blocks from the center to the first ground at the height of the deck, on each side.
	var to_start: int
	var to_end: int
	var deck_y: int

func find_center(column: Vector2i, shape: TerrainShape) -> Vector2i:
	for axis: Vector2i in AXES:
		for distance: int in range(-search_distance, search_distance + 1, SEARCH_STEP):
			var spot: Vector2i = column + axis * distance
			if shape.is_in_ravine(spot.x, spot.y) and _find_crossing_or_null(spot, shape):
				return spot
	return column

func fits(column: Vector2i, shape: TerrainShape) -> bool:
	return _find_crossing_or_null(column, shape) != null

func draw(plan: LandmarkPlan, rng: RandomNumberGenerator, shape: TerrainShape) -> void:
	var crossing: Crossing = _find_crossing_or_null(Vector2i(plan.origin.x, plan.origin.z), shape)
	var across: Vector2i = Vector2i(crossing.axis.y, crossing.axis.x)
	var length: int = crossing.to_start + crossing.to_end
	for along: int in range(-crossing.to_start, crossing.to_end + 1):
		var progress: float = (along + crossing.to_start) / float(length)
		var deck_y: int = crossing.deck_y - roundi(MAX_SAG * sin(progress * PI)) - 1 - plan.origin.y
		var is_end: bool = along == -crossing.to_start or along == crossing.to_end
		for side: int in range(-2, 3):
			var column: Vector2i = crossing.axis * along + across * side
			var deck: Vector3i = Vector3i(column.x, deck_y, column.y)
			if absi(side) < 2:
				plan.put_box(deck + Vector3i.UP, deck + Vector3i.UP * 3, BlockRegistry.AIR_ID)
				if is_end or rng.randf() > LOST_PLANK_CHANCE:
					plan.put(deck, PLANKS.get_id())
			elif is_end:
				plan.put_support(deck + Vector3i.UP, BlockRegistry.LOG_ID, shape)
				plan.put_box(deck, deck + Vector3i.UP * 3, BlockRegistry.LOG_ID)
			else:
				plan.put(deck + Vector3i.UP, BlockRegistry.LOG_ID)

func _find_crossing_or_null(center: Vector2i, shape: TerrainShape) -> Crossing:
	var floor_y: int = shape.get_surface_height(center.x, center.y)
	if floor_y <= RiverCarver.WATER_LEVEL:
		return null
	for axis: Vector2i in AXES:
		var crossing: Crossing = Crossing.new()
		crossing.axis = axis
		crossing.to_start = _get_bank_distance(center, -axis, floor_y, shape)
		crossing.to_end = _get_bank_distance(center, axis, floor_y, shape)
		if maxi(crossing.to_start, crossing.to_end) >= reach:
			continue
		var start: Vector2i = center - axis * crossing.to_start
		var end: Vector2i = center + axis * crossing.to_end
		var start_y: int = shape.get_surface_height(start.x, start.y)
		var end_y: int = shape.get_surface_height(end.x, end.y)
		if absi(start_y - end_y) <= max_bank_difference:
			crossing.deck_y = mini(start_y, end_y)
			return crossing
	return null

## Blocks to the top of the wall: where the ground is high enough and stops climbing fast.
func _get_bank_distance(center: Vector2i, direction: Vector2i, floor_y: int, shape: TerrainShape) -> int:
	for distance: int in range(2, reach):
		var here: Vector2i = center + direction * distance
		var next: Vector2i = here + direction
		var height: int = shape.get_surface_height(here.x, here.y)
		if height >= floor_y + min_depth and shape.get_surface_height(next.x, next.y) <= height + 1:
			return distance
	return reach
