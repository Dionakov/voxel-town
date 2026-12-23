@tool
class_name StrataBiome extends BiomeDefinition
## Colored rock layers that run level across the whole biome, cut into terraces.

const LOWEST_STRATUM: int = 64
## Not World.WORLD_HEIGHT: the biomes load while World itself is loading.
const HIGHEST_STRATUM: int = 160
## From LOWEST_STRATUM up, repeated.
const STRATA: Array[StringName] = [
	&"red_rock", &"red_rock", &"terracotta", &"red_rock", &"red_rock", &"red_rock", &"terracotta",
	&"terracotta", &"limestone_block", &"terracotta", &"red_rock", &"red_rock", &"terracotta",
]

## Blocks per terrace.
@export var step_height: int = 6
## How much of each step is cliff: the rest slopes gently.
@export_range(0.0, 1.0) var cliff_ratio: float = 0.75

## Block id by world y.
var _rock_by_y: PackedByteArray

func build_column_templates() -> void:
	super.build_column_templates()
	_rock_by_y = PackedByteArray()
	for y: int in HIGHEST_STRATUM + 1:
		var is_stratum: bool = y >= LOWEST_STRATUM
		_rock_by_y.append(BlockRegistry.get_by_key(STRATA[(y - LOWEST_STRATUM) % STRATA.size()]).id if is_stratum else BlockRegistry.STONE_ID)

func get_height(raw_height_noise: float, at_landform: float) -> float:
	var height: float = super.get_height(raw_height_noise, at_landform)
	var terrace: float = floorf(height / step_height)
	# 0 at the foot of the terrace, 1 where the next one begins.
	var progress: float = height / step_height - terrace
	var slope: float = progress * (1.0 - cliff_ratio)
	var cliff: float = cliff_ratio if progress > 0.5 else 0.0
	return (terrace + slope + cliff) * step_height

func get_lowest_non_stone(surface_height: int) -> int:
	return mini(LOWEST_STRATUM, super.get_lowest_non_stone(surface_height))

func get_column(surface_height: int, chunk_start_y: int, block_x: int, block_z: int) -> PackedByteArray:
	var column: PackedByteArray = super.get_column(surface_height, chunk_start_y, block_x, block_z)
	var first_y: int = maxi(LOWEST_STRATUM, chunk_start_y - ChunkData.PAD_SIZE)
	var last_y: int = mini(surface_height - 1 - below_block_layers, chunk_start_y + ChunkData.CHUNK_SIZE)
	if first_y > last_y:
		return column
	column = column.duplicate()
	for y: int in range(first_y, last_y + 1):
		column[y - chunk_start_y + ChunkData.PAD_SIZE] = _rock_by_y[y]
	return column
