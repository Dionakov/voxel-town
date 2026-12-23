@tool
class_name LakeCarver extends RefCounted
## Large lakes at the water level of the rivers, some with an island in the middle.

var _noise: FastNoiseLite

func _init(noise_seed: int) -> void:
	_noise = (load("res://world/generation/lake_noise.tres") as FastNoiseLite).duplicate()
	_noise.seed = noise_seed - 4

func move_noise(shift: Vector3) -> void:
	_noise.offset = shift

## height: the surface height of a column, in blocks, before the lake. Returns it once carved: the
## shore, the bed or the island in a lake, height itself elsewhere.
func carve(height: float, block_x: int, block_z: int) -> float:
	var noise: float = _noise.get_noise_2d(block_x, block_z)
	if noise <= Terrain.LAKE_SHORE_START:
		return height
	var flooded: float = lerpf(height, minf(height, Terrain.LAKE_BED_HEIGHT), smoothstep(Terrain.LAKE_SHORE_START, Terrain.LAKE_SHORE_END, noise))
	return lerpf(flooded, Terrain.LAKE_ISLAND_HEIGHT, smoothstep(Terrain.LAKE_ISLAND_START, Terrain.LAKE_ISLAND_END, noise))
