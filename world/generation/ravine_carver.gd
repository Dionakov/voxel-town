@tool
class_name RavineCarver extends RefCounted
## Dry cracks with steep walls through high ground: walk around, or build a bridge.
## Like rivers, they follow the lines where a noise crosses 0.

var _path_noise: FastNoiseLite = FastNoiseLite.new()
var _opening_noise: FastNoiseLite = FastNoiseLite.new()

func _init(noise_seed: int) -> void:
	_path_noise.seed = noise_seed - 5
	_path_noise.frequency = 0.006
	_path_noise.fractal_octaves = 2
	_opening_noise.seed = noise_seed - 6
	_opening_noise.frequency = 0.008
	_opening_noise.fractal_type = FastNoiseLite.FRACTAL_NONE

func move_noise(shift: Vector3) -> void:
	_path_noise.offset = shift
	_opening_noise.offset = shift

## Whether high ground would be cut to the floor here.
func is_open_at(block_x: int, block_z: int) -> bool:
	return absf(_path_noise.get_noise_2d(block_x, block_z)) < Terrain.RAVINE_FLOOR_HALF_WIDTH and _opening_noise.get_noise_2d(block_x, block_z) > Terrain.RAVINE_OPENING_END

## height: the surface height of a column, in blocks, before the ravine. Returns it once carved: the
## floor or a wall in a ravine, height itself elsewhere and on low ground.
func carve(height: float, block_x: int, block_z: int) -> float:
	if height <= Terrain.RAVINE_LOWEST_GROUND:
		return height
	var from_middle: float = absf(_path_noise.get_noise_2d(block_x, block_z))
	if from_middle >= Terrain.RAVINE_TOP_HALF_WIDTH:
		return height
	var full_depth: float = minf(height - Terrain.RAVINE_FLOOR_HEIGHT, Terrain.RAVINE_MAX_DEPTH)
	var opening: float = smoothstep(Terrain.RAVINE_OPENING_START, Terrain.RAVINE_OPENING_END, _opening_noise.get_noise_2d(block_x, block_z))
	var ground_factor: float = smoothstep(Terrain.RAVINE_LOWEST_GROUND, Terrain.RAVINE_FULL_DEPTH_GROUND, height)
	var top_to_floor: float = 1.0 - smoothstep(Terrain.RAVINE_FLOOR_HALF_WIDTH, Terrain.RAVINE_TOP_HALF_WIDTH, from_middle)
	return height - full_depth * opening * ground_factor * top_to_floor
