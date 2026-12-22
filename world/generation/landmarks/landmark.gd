@tool
@abstract class_name Landmark extends Resource
## A place worth walking to. Subclasses draw it into a LandmarkPlan.

@export var name: String
## Names of the biomes it can stand in.
@export var biomes: Array[String] = []
## How often it's picked, compared with the others that fit the biome.
@export var weight: float = 1.0
## Blocks from the center to the farthest block it may write.
@export_range(1, 24) var reach: int = 8
## The ground may rise this much across it.
@export var max_ground_rise: int = 2

@abstract func draw(plan: LandmarkPlan, rng: RandomNumberGenerator, shape: TerrainShape) -> void
