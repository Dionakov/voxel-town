@tool
class_name GroundPlantPlacer extends RefCounted
## Small plants on the biome's surface block, drawn last: where trees and nodes left
## air above it.

var _seed: int

func _init(noise_seed: int) -> void:
	_seed = noise_seed

## Block id by column index (see ColumnPlan).
func plan_plants(plan: ColumnPlan) -> Dictionary[int, int]:
	var plants: Dictionary[int, int] = {}
	for index: int in plan.biome_ids.size():
		var biome: BiomeDefinition = BiomeRegistry.get_biome(plan.biome_ids[index])
		if biome.ground_plants.is_empty():
			continue
		var block: Vector2i = plan.to_block(index)
		var plant: BlockType = _pick_ground_plant_or_null(biome, _roll(block.x, block.y))
		if plant:
			plants[index] = plant.id
	return plants

## roll: 0..1. Each plant takes a share of that range as wide as its chance; what's left is bare.
static func _pick_ground_plant_or_null(biome: BiomeDefinition, roll: float) -> BlockType:
	for plant: BlockType in biome.ground_plants:
		roll -= biome.ground_plants[plant]
		if roll < 0.0:
			return plant
	return null

func draw(canvas: ChunkCanvas, chunk_start_y: int, plan: ColumnPlan) -> void:
	for index: int in plan.ground_plants:
		var local_y: int = plan.heights[index] - chunk_start_y
		if local_y != clampi(local_y, 0, ChunkData.CHUNK_SIZE):
			continue
		var column: Vector2i = ColumnPlan.to_local(index)
		var spot: Vector3i = Vector3i(column.x, local_y, column.y)
		var biome: BiomeDefinition = BiomeRegistry.get_biome(plan.biome_ids[index])
		if canvas.get_block(spot + Vector3i.DOWN) == biome.surface_block.id:
			canvas.put_over_air(spot, plan.ground_plants[index])

## 0..1, fixed per column and seed.
func _roll(block_x: int, block_z: int) -> float:
	return HashRandom.get_fraction(hash(Vector4i(block_x, block_z, _seed, 0x9a55)))
