@tool
class_name GroundPlantPlacer extends RefCounted
## Small plants (tall grass) on the biome's surface block. Spots are picked while the columns
## are filled and drawn last, where trees and nodes left air above grass.

var _seed: int

func _init(noise_seed: int) -> void:
	_seed = noise_seed

## biome must have a ground_plant. local_surface: the column's first air block, in chunk coordinates.
func pick(biome: BiomeDefinition, local_surface: Vector3i, block_x: int, block_z: int, spots: Dictionary[Vector3i, int]) -> void:
	if local_surface.y != clampi(local_surface.y, 0, ChunkData.CHUNK_SIZE):
		return
	if _roll(block_x, block_z) < biome.ground_plant_density:
		spots[local_surface] = biome.ground_plant.id

func place(canvas: ChunkCanvas, spots: Dictionary[Vector3i, int]) -> void:
	for spot: Vector3i in spots:
		if canvas.get_block(spot + Vector3i.DOWN) == BlockRegistry.GRASS_ID:
			canvas.put_over_air(spot, spots[spot])

## 0..1, fixed per column and seed.
func _roll(block_x: int, block_z: int) -> float:
	return (hash(Vector4i(block_x, block_z, _seed, 0x9a55)) & 0xFFFF) / 65536.0
