@tool
class_name GroundPlantPlacer extends RefCounted
## Small plants on the biome's surface block, drawn last: where trees and nodes left
## air above it.

const BANK_PLANT_CHANCE: float = 0.55
## From a column's index in a ColumnPlan to those of the 4 columns around it.
const NEIGHBOR_INDEX_OFFSETS: Array[int] = [-1, 1, -ChunkData.DATA_SIZE, ChunkData.DATA_SIZE]

var _seed: int

func _init(noise_seed: int) -> void:
	_seed = noise_seed

## Block id by column index (see ColumnPlan).
func plan_plants(plan: ColumnPlan) -> Dictionary[int, int]:
	var plants: Dictionary[int, int] = {}
	for index: int in plan.biome_ids.size():
		var biome: BiomeDefinition = BiomeRegistry.get_biome(plan.biome_ids[index])
		var is_bank: bool = biome.bank_plant and not biome.is_frozen and _is_next_to_water(plan, index)
		if biome.ground_plants.is_empty() and not is_bank:
			continue
		var block: Vector2i = plan.to_block(index)
		var roll: float = _roll(block.x, block.y)
		if not is_bank:
			var plant: BlockType = _pick_ground_plant_or_null(biome, roll)
			if plant:
				plants[index] = plant.id
		elif roll < BANK_PLANT_CHANCE:
			plants[index] = biome.bank_plant.id
	return plants

## roll: 0..1. Each plant takes a share of that range as wide as its chance; what's left is bare.
static func _pick_ground_plant_or_null(biome: BiomeDefinition, roll: float) -> BlockType:
	for plant: BlockType in biome.ground_plants:
		roll -= biome.ground_plants[plant]
		if roll < 0.0:
			return plant
	return null

## False in the padding: only the chunk that owns a plant draws it.
static func _is_next_to_water(plan: ColumnPlan, index: int) -> bool:
	var above_water: int = plan.heights[index] - Terrain.WATER_LEVEL
	if above_water < 0 or above_water > 1 or ColumnPlan.is_padding(index):
		return false
	return NEIGHBOR_INDEX_OFFSETS.any(func(to_neighbor: int) -> bool:
		var neighbor_height: int = plan.heights[index + to_neighbor]
		return neighbor_height <= Terrain.WATER_LEVEL and neighbor_height < plan.heights[index])

func draw(canvas: ChunkCanvas, chunk_start_y: int, plan: ColumnPlan) -> void:
	for index: int in plan.ground_plants:
		var local_y: int = plan.heights[index] - chunk_start_y
		if local_y != clampi(local_y, 0, ChunkData.CHUNK_SIZE):
			continue
		var column: Vector2i = ColumnPlan.to_local(index)
		var spot: Vector3i = Vector3i(column.x, local_y, column.y)
		var biome: BiomeDefinition = BiomeRegistry.get_biome(plan.biome_ids[index])
		var ground_id: int = canvas.get_block(spot + Vector3i.DOWN)
		var is_surface: bool = ground_id == biome.surface_block.id
		var is_shore: bool = plan.heights[index] <= Terrain.WATER_LEVEL and ground_id == biome.shore_block.id
		if is_surface or is_shore:
			canvas.put_over_air(spot, plan.ground_plants[index])

## 0..1, fixed per column and seed.
func _roll(block_x: int, block_z: int) -> float:
	return HashRandom.get_fraction(hash(Vector4i(block_x, block_z, _seed, 0x9a55)))
