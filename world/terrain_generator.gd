class_name TerrainGenerator extends RefCounted

const MAX_HEIGHT: int = 90
const MIN_HEIGHT: int = 64

var _biome_noise: FastNoiseLite = load("res://world/biome_noise.tres")

var _empty_chunk: ChunkData
var _stone_chunk: ChunkData

func _init(noise_seed: int):
	_biome_noise.seed = noise_seed
	var current_biome_seed: int = noise_seed
	for biome: BiomeDefinition in BiomeRegistry.biomes:
		biome.height_noise = biome.height_noise.duplicate()
		biome.height_noise.seed = current_biome_seed
		biome.build_column_templates()
		current_biome_seed += 1
	_empty_chunk = _build_chunk_data_filled_with(ChunkData.AIR_ID)
	_stone_chunk = _build_chunk_data_filled_with(ChunkData.STONE_ID)

func get_surface_height(block_x: int, block_z: int) -> int:
	return roundi(_get_height_noise_2d(block_x, block_z))

func _get_height_noise_2d(block_x: int, block_z: int) -> float:
	var biomes: Array[BiomeDefinition] = get_biomes(block_x, block_z)
	assert(biomes.size() == 2)
	var biome_1_height: float = _get_biome_height_noise_2d(biomes[0], block_x, block_z)
	var biome_2_height: float = _get_biome_height_noise_2d(biomes[1], block_x, block_z)
	var biome_value: float = get_biome_value(block_x, block_z)
	var weight: float = biome_value - floorf(biome_value)
	weight = smoothstep(0.4, 0.6, weight)
	var height: float = lerp(biome_1_height, biome_2_height, weight)
	return height

# noise with steepness curve applied
func _get_biome_height_noise_2d(biome: BiomeDefinition, block_x: int, block_z: int) -> float:
	var raw_height_noise: float = biome.height_noise.get_noise_2d(block_x, block_z)
	return biome.height_curve.sample(raw_height_noise)

func get_biomes(block_x: int, block_z: int) -> Array[BiomeDefinition]:
	var biomes: Array[BiomeDefinition] = []
	var biome_value: float = get_biome_value(block_x, block_z)

	var biome_1_value: int = floori(biome_value)
	biomes.append(BiomeRegistry.get_biome_by_value(biome_1_value))

	var biome_2_value: int = ceili(biome_value)
	biomes.append(BiomeRegistry.get_biome_by_value(biome_2_value))

	return biomes
	
func get_biome(block_x: int, block_z: int) -> BiomeDefinition:
	var biome_value: int = roundi(get_biome_value(block_x, block_z))
	return BiomeRegistry.get_biome_by_value(biome_value)

func get_biome_value(block_x: int, block_z: int) -> float:
	var biome_noise_value: float = (_biome_noise.get_noise_2d(block_x, block_z) + 1) / 2
	biome_noise_value *= BiomeRegistry.biomes.size() - 1
	return biome_noise_value


func _build_chunk_data_filled_with(block_type: int) -> ChunkData:
	var blocks = PackedByteArray([])
	blocks.resize(ChunkData.DATA_BLOCK_COUNT)
	blocks.fill(block_type)
	var data: ChunkData = ChunkData.new(blocks, ChunkData.CHUNK_BLOCK_COUNT if block_type == ChunkData.AIR_ID else 0, false)
	data.is_enclosed = ChunkData.compute_is_enclosed(data)
	return data


func generate(chunk_position: Vector3i) -> ChunkData:
	var chunk_start: Vector3i = chunk_position * ChunkData.CHUNK_SIZE
	var chunk_end: Vector3i = (chunk_position + Vector3i.ONE) * ChunkData.CHUNK_SIZE - Vector3i.ONE

	# Chunk is above highest peak: just air
	if chunk_start.y > MAX_HEIGHT + ChunkData.PAD_SIZE:
		return _empty_chunk
	# Chunk max is below sea level - layers count other than stone: just stone
	if chunk_end.y < MIN_HEIGHT - ChunkData.PAD_SIZE:
		return _stone_chunk

	var blocks := PackedByteArray()

	# Number of air blocks, not including neighbors
	var air_count: int = 0
	var data_range = range(-ChunkData.PAD_SIZE, ChunkData.CHUNK_SIZE + ChunkData.PAD_SIZE)
	for z in data_range:
		for x in data_range:
			var block_x = chunk_start.x + x
			var block_z = chunk_start.z + z
			var terrain_height = get_surface_height(block_x, block_z)
			var biome: BiomeDefinition = get_biome(block_x, block_z)
			blocks.append_array(biome.generate(terrain_height, chunk_start.y, block_x, block_z))

			# not a neighbor column
			if x == clampi(x, 0, ChunkData.CHUNK_SIZE - 1) and z == clampi(z, 0, ChunkData.CHUNK_SIZE - 1):
				air_count += ChunkData.CHUNK_SIZE - terrain_height
	
	var data: ChunkData = ChunkData.new(blocks, air_count, false)
	data.is_enclosed = ChunkData.compute_is_enclosed(data)
	return data
