@tool
class_name TerrainGenerator extends RefCounted

const MAX_HEIGHT: int = 90
const MIN_HEIGHT: int = 64

## Own copies of the noises: setting this generator's seed must not change the shared
## resources, or two generators (game, terrain lab, tests) would overwrite each other's seed.
var _biome_noise: FastNoiseLite
## Height noise per biome id.
var _height_noises: Array[FastNoiseLite] = []

static var empty_chunk: ChunkData
static var stone_chunk: ChunkData

static func _static_init() -> void:
	empty_chunk = build_chunk_data_filled_with(ChunkData.AIR_ID)
	stone_chunk = build_chunk_data_filled_with(ChunkData.STONE_ID)

func _init(noise_seed: int):
	_biome_noise = (load("res://world/biome_noise.tres") as FastNoiseLite).duplicate()
	_biome_noise.seed = noise_seed
	_height_noises.resize(BiomeRegistry.biomes.size())
	var current_biome_seed: int = noise_seed
	for biome: BiomeDefinition in BiomeRegistry.biomes:
		var height_noise: FastNoiseLite = biome.height_noise.duplicate()
		height_noise.seed = current_biome_seed
		_height_noises[biome.id] = height_noise
		# Templates don't depend on the seed, so rebuilding them on the shared biome is harmless.
		biome.build_column_templates()
		current_biome_seed += 1

func get_surface_height(block_x: int, block_z: int) -> int:
	return _get_surface_height_for(get_biome_value(block_x, block_z), block_x, block_z)

## Takes the biome value so a caller that already has it doesn't sample the biome noise again.
func _get_surface_height_for(biome_value: float, block_x: int, block_z: int) -> int:
	var weight: float = smoothstep(0.4, 0.6, biome_value - floorf(biome_value))
	var lower_biome: BiomeDefinition = BiomeRegistry.get_biome_by_value(floori(biome_value))
	# Far from a border only one biome counts: skip the other noise.
	if weight == 0.0:
		return roundi(_get_biome_height(lower_biome, block_x, block_z))
	var upper_biome: BiomeDefinition = BiomeRegistry.get_biome_by_value(ceili(biome_value))
	if weight == 1.0:
		return roundi(_get_biome_height(upper_biome, block_x, block_z))
	return roundi(lerpf(_get_biome_height(lower_biome, block_x, block_z), _get_biome_height(upper_biome, block_x, block_z), weight))

## Noise with the biome's height curve applied.
func _get_biome_height(biome: BiomeDefinition, block_x: int, block_z: int) -> float:
	var raw_height_noise: float = _height_noises[biome.id].get_noise_2d(block_x, block_z)
	return biome.height_curve.sample(raw_height_noise)

func get_biomes(block_x: int, block_z: int) -> Array[BiomeDefinition]:
	var biome_value: float = get_biome_value(block_x, block_z)
	return [BiomeRegistry.get_biome_by_value(floori(biome_value)), BiomeRegistry.get_biome_by_value(ceili(biome_value))]

func get_biome(block_x: int, block_z: int) -> BiomeDefinition:
	return BiomeRegistry.get_biome_by_value(roundi(get_biome_value(block_x, block_z)))

func get_biome_value(block_x: int, block_z: int) -> float:
	var biome_noise_value: float = (_biome_noise.get_noise_2d(block_x, block_z) + 1) / 2
	biome_noise_value *= BiomeRegistry.biomes.size() - 1
	return biome_noise_value


static func build_chunk_data_filled_with(block_type: int) -> ChunkData:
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
		return empty_chunk
	# Chunk max is below sea level - layers count other than stone: just stone
	if chunk_end.y < MIN_HEIGHT - ChunkData.PAD_SIZE:
		return stone_chunk

	var blocks := PackedByteArray()

	# Number of air blocks, not including neighbors
	var air_count: int = 0
	var data_range = range(-ChunkData.PAD_SIZE, ChunkData.CHUNK_SIZE + ChunkData.PAD_SIZE)
	for z in data_range:
		for x in data_range:
			var block_x = chunk_start.x + x
			var block_z = chunk_start.z + z
			var biome_value: float = get_biome_value(block_x, block_z)
			var terrain_height: int = _get_surface_height_for(biome_value, block_x, block_z)
			var biome: BiomeDefinition = BiomeRegistry.get_biome_by_value(roundi(biome_value))
			blocks.append_array(biome.generate(terrain_height, chunk_start.y, block_x, block_z))

			# not a neighbor column
			if x == clampi(x, 0, ChunkData.CHUNK_SIZE - 1) and z == clampi(z, 0, ChunkData.CHUNK_SIZE - 1):
				# Blocks below the surface are solid: count them inside this chunk's 16 layers only.
				var solid_count: int = clampi(terrain_height - chunk_start.y, 0, ChunkData.CHUNK_SIZE)
				air_count += ChunkData.CHUNK_SIZE - solid_count
	
	var data: ChunkData = ChunkData.new(blocks, air_count, false)
	data.is_enclosed = ChunkData.compute_is_enclosed(data)
	return data
