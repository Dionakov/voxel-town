class_name TerrainGenerator extends RefCounted

var _noise: FastNoiseLite = load("res://world/terrain_noise.tres")

# Main terrain steepness and translation to world height
var _steepness_curve: Curve = load("res://world/terrain_steepness_curve.tres")

const NOISE_MIN := -0.86
const NOISE_MAX := 0.79
const MIN_HEIGHT := 64
const MAX_HEIGHT := 90
const HEIGHT_SCALE: float = (MAX_HEIGHT - MIN_HEIGHT) / (NOISE_MAX - NOISE_MIN)

const GRASS_LAYERS: int = 1
const DIRT_LAYERS: int = 3

const TOTAL_LAYERS = GRASS_LAYERS + DIRT_LAYERS

var _column_templates: Array[PackedByteArray] = [] # index: grass_height 0..16

func _init(noise_seed: int):
	_noise.seed = noise_seed
	_steepness_curve.min_domain = NOISE_MIN
	_steepness_curve.max_domain = NOISE_MAX
	_steepness_curve.min_value = MIN_HEIGHT
	_steepness_curve.max_value = MAX_HEIGHT
	_build_column_templates()

func get_surface_height(block_x: int, block_z: int) -> int:
	return roundi(_get_noise_2d(block_x, block_z))

# noise with steepness curve applied
func _get_noise_2d(block_x: int, block_z: int) -> float:
	var raw_noise: float = _noise.get_noise_2d(block_x, block_z)
	return _steepness_curve.sample(raw_noise)
	

func _build_chunk_data_filled_with(block_type: int):
	var blocks = PackedByteArray([])
	blocks.resize(ChunkData.DATA_BLOCK_COUNT)
	blocks.fill(block_type)
	return ChunkData.new(blocks, ChunkData.CHUNK_BLOCK_COUNT if block_type == ChunkData.AIR_ID else 0)

func _build_column_templates() -> void:  # call from _init
	for g in ChunkData.DATA_SIZE + TOTAL_LAYERS - 1:
		var col := PackedByteArray()
		col.resize(ChunkData.DATA_SIZE)
		var d: int = maxi(g - GRASS_LAYERS, -ChunkData.PAD_SIZE)
		var s: int = maxi(d - DIRT_LAYERS, -ChunkData.PAD_SIZE)
		for y in range(-ChunkData.PAD_SIZE, ChunkData.CHUNK_SIZE + ChunkData.PAD_SIZE):
			col[y + ChunkData.PAD_SIZE] = ChunkData.STONE_ID if y < s else (ChunkData.DIRT_ID if y < d else (ChunkData.GRASS_ID if y < g else ChunkData.AIR_ID))
		_column_templates.append(col)


func generate(chunk_position: Vector3i) -> ChunkData:
	var chunk_start: Vector3i = chunk_position * ChunkData.CHUNK_SIZE
	var chunk_end: Vector3i = (chunk_position + Vector3i.ONE) * ChunkData.CHUNK_SIZE - Vector3i.ONE

	# Chunk is above highest peak: just air
	if chunk_start.y > MAX_HEIGHT + ChunkData.PAD_SIZE:
		return _build_chunk_data_filled_with(ChunkData.AIR_ID)
	# Chunk max is below sea level - layers count other than stone: just stone
	if chunk_end.y < MIN_HEIGHT - ChunkData.PAD_SIZE:
		return _build_chunk_data_filled_with(ChunkData.STONE_ID)

	var blocks := PackedByteArray()

	# Number of air blocks, not including neighbors
	var air_count: int = 0
	var data_range = range(-ChunkData.PAD_SIZE, ChunkData.CHUNK_SIZE + ChunkData.PAD_SIZE)
	for z in data_range:
		for x in data_range:
			var h: int = roundi(_get_noise_2d(chunk_start.x + x, chunk_start.z + z))
			var g: int = clampi(h - chunk_start.y, 0, ChunkData.DATA_SIZE + TOTAL_LAYERS - 2)
			blocks.append_array(_column_templates[g])

			# not a neighbor column
			if x == clampi(x, 0, ChunkData.CHUNK_SIZE - 1) and z == clampi(z, 0, ChunkData.CHUNK_SIZE - 1):
				air_count += ChunkData.CHUNK_SIZE - g
	
	return ChunkData.new(blocks, air_count)
