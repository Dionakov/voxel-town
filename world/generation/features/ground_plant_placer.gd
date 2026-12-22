@tool
class_name GroundPlantPlacer extends RefCounted
## Small plants on the biome's surface block, drawn last: where trees and nodes left
## air above it.

const BANK_PLANT_CHANCE: float = 0.55

var _seed: int

func _init(noise_seed: int) -> void:
	_seed = noise_seed

## Block id by column index (see ColumnPlan).
func plan_plants(plan: ColumnPlan) -> Dictionary[int, int]:
	var plants: Dictionary[int, int] = {}
	var biome_id: int = -1
	var biome: BiomeDefinition
	var any_plant_chance: float = 0.0
	for index: int in plan.biome_ids.size():
		if plan.biome_ids[index] != biome_id:
			biome_id = plan.biome_ids[index]
			biome = BiomeRegistry.get_biome(biome_id)
			any_plant_chance = 0.0
			for chance: float in biome.ground_plants.values():
				any_plant_chance += chance
		var is_bank: bool = biome.bank_plant and not biome.is_frozen and _is_next_to_water(plan, index)
		if any_plant_chance == 0.0 and not is_bank:
			continue
		var block: Vector2i = plan.to_block(index)
		var roll: float = _roll(block.x, block.y)
		if is_bank:
			if roll < BANK_PLANT_CHANCE:
				plants[index] = biome.bank_plant.id
			continue
		if roll >= any_plant_chance:
			continue
		for plant: BlockType in biome.ground_plants:
			roll -= biome.ground_plants[plant]
			if roll < 0.0:
				plants[index] = plant.id
				break
	return plants

## False in the padding: only the chunk that owns a plant draws it.
static func _is_next_to_water(plan: ColumnPlan, index: int) -> bool:
	var above_water: int = plan.heights[index] - RiverCarver.WATER_LEVEL
	if above_water < 0 or above_water > 1 or ColumnPlan.is_padding(index):
		return false
	return [-1, 1, -ChunkData.DATA_SIZE, ChunkData.DATA_SIZE].any(func(to_neighbor: int) -> bool:
		return plan.heights[index + to_neighbor] < mini(plan.heights[index], RiverCarver.WATER_LEVEL + 1))

func draw(canvas: ChunkCanvas, chunk_start_y: int, plan: ColumnPlan) -> void:
	for index: int in plan.ground_plants:
		var local_y: int = plan.heights[index] - chunk_start_y
		if local_y != clampi(local_y, 0, ChunkData.CHUNK_SIZE):
			continue
		var column: Vector2i = ColumnPlan.to_local(index)
		var spot: Vector3i = Vector3i(column.x, local_y, column.y)
		var biome: BiomeDefinition = BiomeRegistry.get_biome(plan.biome_ids[index])
		var ground_id: int = canvas.get_block(spot + Vector3i.DOWN)
		if ground_id == biome.surface_block.id or (plan.heights[index] <= RiverCarver.WATER_LEVEL and ground_id == biome.shore_block.id):
			canvas.put_over_air(spot, plan.ground_plants[index])

## 0..1, fixed per column and seed.
func _roll(block_x: int, block_z: int) -> float:
	return (hash(Vector4i(block_x, block_z, _seed, 0x9a55)) & 0xFFFF) / 65536.0
