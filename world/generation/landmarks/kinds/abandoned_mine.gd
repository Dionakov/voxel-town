@tool
class_name AbandonedMine extends Landmark
## A gallery dug into a hillside, held up by wooden frames, down to an ore node left behind.

const DIRECTIONS: Array[Vector2i] = [Vector2i.LEFT, Vector2i.RIGHT, Vector2i.UP, Vector2i.DOWN]
const RUBBLE: BlockType = preload("res://blocks/data/gravel.tres")
const PLANKS: BlockType = preload("res://blocks/data/planks.tres")
const FLOOR_BLOCKS_PER_STEP_DOWN: int = 3
const BLOCKS_BETWEEN_FRAMES: int = 4
const GALLERY_LENGTH: int = 18
const ROOM_HALF_WIDTH: int = 3
const ROOM_HEIGHT: int = 4
const RUBBLE_CHANCE: float = 0.12

## How much the hill must rise from the entrance to above the room.
@export var least_rise: int = 7

func fits(column: Vector2i, shape: TerrainShape) -> bool:
	var ground: int = shape.get_surface_height(column.x, column.y)
	if ground <= RiverCarver.WATER_LEVEL + 1 or ground > HIGHEST_GROUND:
		return false
	var direction: Vector2i = _get_uphill(column, shape)
	for distance: int in range(6, reach + 1, 3):
		var above: Vector2i = column + direction * distance
		@warning_ignore("integer_division")
		var rise_needed: int = mini(least_rise, 3 + distance / 3)
		if shape.get_surface_height(above.x, above.y) - ground < rise_needed:
			return false
	var front: Vector2i = column - direction * 4
	return absi(shape.get_surface_height(front.x, front.y) - ground) <= 2

func draw(plan: LandmarkPlan, rng: RandomNumberGenerator, shape: TerrainShape) -> void:
	var direction: Vector2i = _get_uphill(Vector2i(plan.origin.x, plan.origin.z), shape)
	for distance: int in range(-1, GALLERY_LENGTH):
		var floor_y: int = _get_floor(distance)
		var has_frame: bool = posmod(distance, BLOCKS_BETWEEN_FRAMES) == 0
		for side: int in range(-2, 3):
			var spot: Vector3i = _to_offset(direction, distance, side, floor_y)
			if absi(side) < 2:
				plan.put_box(spot, spot + Vector3i.UP * 2, BlockRegistry.AIR_ID)
				plan.put(spot + Vector3i.DOWN, RUBBLE.get_id())
				if absi(side) == 1 and rng.randf() < RUBBLE_CHANCE:
					plan.put(spot, RUBBLE.get_id())
			elif has_frame:
				plan.put_support(spot, BlockRegistry.LOG_ID, shape)
				plan.put_box(spot, spot + Vector3i.UP * 2, BlockRegistry.LOG_ID)
			if has_frame:
				plan.put(spot + Vector3i.UP * 3, PLANKS.get_id())
	_draw_room(plan, direction, rng)

func _draw_room(plan: LandmarkPlan, direction: Vector2i, rng: RandomNumberGenerator) -> void:
	var floor_y: int = _get_floor(GALLERY_LENGTH)
	for distance: int in range(GALLERY_LENGTH, reach):
		for side: int in range(-ROOM_HALF_WIDTH, ROOM_HALF_WIDTH + 1):
			var spot: Vector3i = _to_offset(direction, distance, side, floor_y)
			plan.put_box(spot, spot + Vector3i.UP * (ROOM_HEIGHT - 1), BlockRegistry.AIR_ID)
			plan.put(spot + Vector3i.DOWN, RUBBLE.get_id())
			var is_corner: bool = absi(side) == ROOM_HALF_WIDTH and (distance == GALLERY_LENGTH or distance == reach - 1)
			if is_corner:
				plan.put_box(spot, spot + Vector3i.UP * (ROOM_HEIGHT - 1), BlockRegistry.LOG_ID)
			elif absi(side) == ROOM_HALF_WIDTH and rng.randf() < RUBBLE_CHANCE:
				plan.put(spot, RUBBLE.get_id())
	@warning_ignore("integer_division")
	plan.node_anchors.append(plan.origin + _to_offset(direction, (GALLERY_LENGTH + reach) / 2, 0, floor_y - 1))

static func _get_floor(distance: int) -> int:
	@warning_ignore("integer_division")
	return -maxi(distance, 0) / FLOOR_BLOCKS_PER_STEP_DOWN

static func _to_offset(direction: Vector2i, distance: int, side: int, y: int) -> Vector3i:
	var column: Vector2i = direction * distance + Vector2i(-direction.y, direction.x) * side
	return Vector3i(column.x, y, column.y)

func _get_uphill(column: Vector2i, shape: TerrainShape) -> Vector2i:
	var best: Vector2i = DIRECTIONS[0]
	var highest: int = 0
	for direction: Vector2i in DIRECTIONS:
		var above: Vector2i = column + direction * 9
		var height: int = shape.get_surface_height(above.x, above.y)
		if height > highest:
			highest = height
			best = direction
	return best
