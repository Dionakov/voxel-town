@tool
class_name RavineCarver extends RefCounted
## Dry cracks with steep walls through high ground: walk around, or build a bridge.
## Like rivers, they follow the lines where a noise crosses 0.

const FLOOR_HEIGHT: float = 66.0
const MAX_DEPTH: float = 28.0
## Lower ground stays whole: the crack would be too shallow to matter.
const LOWEST_GROUND: float = 73.0
const FULL_DEPTH_GROUND: float = 78.0
## In noise units: the flat floor, then the walls.
const FLOOR_HALF_WIDTH: float = 0.026
const TOP_HALF_WIDTH: float = 0.045
## Along the crack, a slower noise decides where it opens. The ends are ramps.
const OPENING_START: float = 0.05
const OPENING_END: float = 0.22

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
	return absf(_path_noise.get_noise_2d(block_x, block_z)) < FLOOR_HALF_WIDTH and _opening_noise.get_noise_2d(block_x, block_z) > OPENING_END

## height: the surface height of a column, in blocks, before the ravine. Returns it once carved: the
## floor or a wall in a ravine, height itself elsewhere and on low ground.
func carve(height: float, block_x: int, block_z: int) -> float:
	if height <= LOWEST_GROUND:
		return height
	var from_middle: float = absf(_path_noise.get_noise_2d(block_x, block_z))
	if from_middle >= TOP_HALF_WIDTH:
		return height
	var opening: float = smoothstep(OPENING_START, OPENING_END, _opening_noise.get_noise_2d(block_x, block_z))
	var depth: float = minf(height - FLOOR_HEIGHT, MAX_DEPTH) * opening * smoothstep(LOWEST_GROUND, FULL_DEPTH_GROUND, height)
	return height - depth * (1.0 - smoothstep(FLOOR_HALF_WIDTH, TOP_HALF_WIDTH, from_middle))
