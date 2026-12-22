@tool
@abstract class_name Landmark extends Resource
## A place worth walking to. Subclasses draw it into a LandmarkPlan.

## The world ends at World.WORLD_HEIGHT chunks: leaves room for the tallest landmark.
const HIGHEST_GROUND: int = 112

@export var name: String
## Names of the biomes it can stand in.
@export var biomes: Array[String] = []
## Old roads join those.
@export var is_built_by_people: bool = false
## How often it's picked, compared with the others that fit the biome.
@export var weight: float = 1.0
## Blocks from the center to the farthest block it may write.
@export_range(1, 24) var reach: int = 8
## The ground may rise this much across it.
@export var max_ground_rise: int = 2

## Whether its center belongs on a river bed instead of dry ground.
func stands_in_water() -> bool:
	return false

## Lets it move from the spot that was picked to a better one nearby.
func find_center(column: Vector2i, _shape: TerrainShape) -> Vector2i:
	return column

func fits(column: Vector2i, shape: TerrainShape) -> bool:
	var center_height: int = shape.get_surface_height(column.x, column.y)
	var lowest: int = center_height
	var highest: int = center_height
	for step: int in 8:
		var edge: Vector2i = column + Vector2i((Vector2.from_angle(step * TAU / 8.0) * reach * 0.8).round())
		var height: int = shape.get_surface_height(edge.x, edge.y)
		lowest = mini(lowest, height)
		highest = maxi(highest, height)
	return lowest > RiverCarver.WATER_LEVEL and highest <= HIGHEST_GROUND and highest - lowest <= max_ground_rise

@abstract func draw(plan: LandmarkPlan, rng: RandomNumberGenerator, shape: TerrainShape) -> void
