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
		if any_plant_chance == 0.0:
			continue
		var block: Vector2i = plan.to_block(index)
		var roll: float = _roll(block.x, block.y)
		if roll >= any_plant_chance:
			continue
		for plant: BlockType in biome.ground_plants:
			roll -= biome.ground_plants[plant]
			if roll < 0.0:
				plants[index] = plant.id
				break
	return plants

func draw(canvas: ChunkCanvas, chunk_start_y: int, plan: ColumnPlan) -> void:
	for index: int in plan.ground_plants:
		var local_y: int = plan.heights[index] - chunk_start_y
		if local_y != clampi(local_y, 0, ChunkData.CHUNK_SIZE):
			continue
		var column: Vector2i = ColumnPlan.to_local(index)
		var spot: Vector3i = Vector3i(column.x, local_y, column.y)
		if canvas.get_block(spot + Vector3i.DOWN) == BiomeRegistry.get_biome(plan.biome_ids[index]).surface_block.id:
			canvas.put_over_air(spot, plan.ground_plants[index])

## 0..1, fixed per column and seed.
func _roll(block_x: int, block_z: int) -> float:
	return (hash(Vector4i(block_x, block_z, _seed, 0x9a55)) & 0xFFFF) / 65536.0
