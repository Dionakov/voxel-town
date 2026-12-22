@tool
class_name BrokenBridge extends Landmark
## A stone bridge over a river, whose middle has fallen in: a place to cross, once repaired.

const DECK_HEIGHT: int = RiverCarver.WATER_LEVEL + 2
const PILLAR_SPACING: int = 5

## Of the ground at both ends, above the water.
@export var max_bank_height: int = 10

func stands_in_water() -> bool:
	return true

func fits(column: Vector2i, shape: TerrainShape) -> bool:
	return _find_axis(column, shape) != Vector2i.ZERO

func draw(plan: LandmarkPlan, rng: RandomNumberGenerator, shape: TerrainShape) -> void:
	var center: Vector2i = Vector2i(plan.origin.x, plan.origin.z)
	var axis: Vector2i = _find_axis(center, shape)
	var across: Vector2i = Vector2i(axis.y, axis.x)
	var first: int = -_get_bank_distance(center, -axis, shape)
	var last: int = _get_bank_distance(center, axis, shape)
	var gap_start: int = rng.randi_range(first + 4, 0)
	var gap_end: int = gap_start + rng.randi_range(3, 5)
	for along: int in range(first, last + 1):
		var from_gap: int = maxi(gap_start - along, along - gap_end)
		for side: int in range(-2, 3):
			var is_edge: bool = absi(side) == 2
			# The deck ends in a ragged line on both sides of the gap.
			if from_gap < rng.randi_range(0, 1):
				continue
			var column: Vector2i = axis * along + across * side
			var deck: Vector3i = Vector3i(column.x, DECK_HEIGHT - 1 - plan.origin.y, column.y)
			plan.put(deck, RuinedHouse.pick_brick(rng))
			if is_edge and rng.randf() < 0.75:
				plan.put(deck + Vector3i.UP, RuinedHouse.pick_brick(rng))
			elif not is_edge:
				plan.put_box(deck + Vector3i.UP, deck + Vector3i.UP * 4, BlockRegistry.AIR_ID)
			if posmod(along, PILLAR_SPACING) == 0 and side != 0:
				plan.put_support(deck, RuinedHouse.pick_brick(rng), shape)

## The way across the river, along x or z: zero when neither has two low banks within reach.
func _find_axis(column: Vector2i, shape: TerrainShape) -> Vector2i:
	for axis: Vector2i in [Vector2i.RIGHT, Vector2i.DOWN]:
		var width: int = _get_bank_distance(column, axis, shape) + _get_bank_distance(column, -axis, shape)
		if width >= 10 and width <= reach * 2 and _get_bank_distance(column, axis, shape) >= 5 and _get_bank_distance(column, -axis, shape) >= 5:
			return axis
	return Vector2i.ZERO

## Blocks to the first dry ground. More than reach * 2 when there's none.
func _get_bank_distance(column: Vector2i, direction: Vector2i, shape: TerrainShape) -> int:
	for distance: int in range(1, reach + 1):
		var spot: Vector2i = column + direction * distance
		var height: int = shape.get_surface_height(spot.x, spot.y)
		if height > RiverCarver.WATER_LEVEL:
			return distance if height <= RiverCarver.WATER_LEVEL + max_bank_height else reach * 3
	return reach * 3
