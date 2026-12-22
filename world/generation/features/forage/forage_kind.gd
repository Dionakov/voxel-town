@tool
class_name ForageKind extends Resource
## Something small that grows or lies in patches, on top of the biome's surface block.

@export var block: BlockType
## Names of the biomes where a patch can have its center.
@export var biomes: Array[String] = []
## Chance that a forage cell in those biomes holds a patch, 0..1.
@export_range(0.0, 1.0) var patch_chance: float = 0.1
@export_range(1, 8) var patch_radius: int = 5
## How much of the patch is covered at its center, 0..1. It thins out towards the edge.
@export_range(0.0, 1.0) var density: float = 0.6
