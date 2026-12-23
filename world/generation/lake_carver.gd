@tool
class_name LakeCarver extends RefCounted
## Large lakes at the water level of the rivers, some with an island in the middle.

const BED_HEIGHT: float = 57.0
const ISLAND_HEIGHT: float = 67.0
## In noise units: the ground starts to slope down, reaches the bed, then rises to an island.
const SHORE_START: float = 0.37
const SHORE_END: float = 0.47
const ISLAND_START: float = 0.58
const ISLAND_END: float = 0.66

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
	if noise <= SHORE_START:
		return height
	var flooded: float = lerpf(height, minf(height, BED_HEIGHT), smoothstep(SHORE_START, SHORE_END, noise))
	return lerpf(flooded, ISLAND_HEIGHT, smoothstep(ISLAND_START, ISLAND_END, noise))
