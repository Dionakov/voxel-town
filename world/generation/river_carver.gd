@tool
class_name RiverCarver extends RefCounted
## Rivers follow the lines where a noise crosses 0, so they wind, join and never end. All of them
## are at WATER_LEVEL: through hills and mountains they cut a valley, a natural way across.

var _noise: FastNoiseLite

func _init(noise_seed: int) -> void:
	_noise = (load("res://world/generation/river_noise.tres") as FastNoiseLite).duplicate()
	_noise.seed = noise_seed - 2

func move_noise(shift: Vector3) -> void:
	_noise.offset = shift

## height: the surface height of a column, in blocks, before the river. Returns it once carved: the
## bed in the river, the side of the valley next to it, height itself farther away.
func carve(height: float, block_x: int, block_z: int) -> float:
	# The noise is negative on one bank and positive on the other: without its sign, it grows with
	# the distance to the middle.
	var from_middle: float = absf(_noise.get_noise_2d(block_x, block_z))
	if from_middle < Terrain.RIVER_HALF_WIDTH:
		var middle_to_bank: float = from_middle / Terrain.RIVER_HALF_WIDTH
		# Squared for a rounded bed, a parabola from bank to bank, instead of a V.
		return lerpf(Terrain.RIVER_BED_HEIGHT, Terrain.RIVER_BANK_HEIGHT, middle_to_bank ** 2)
	var valley_half_width: float = Terrain.RIVER_VALLEY_HALF_WIDTH + (height - Terrain.WATER_LEVEL) * Terrain.RIVER_VALLEY_WIDENING_PER_BLOCK
	if from_middle >= valley_half_width:
		return height
	return lerpf(Terrain.RIVER_BANK_HEIGHT, height, smoothstep(Terrain.RIVER_HALF_WIDTH, valley_half_width, from_middle))
