extends GdUnitTestSuite

const SURFACE_HEIGHT: int = 90
const CHUNK_START_Y: int = 80

func test_magma_shows_only_inside_a_crack() -> void:
	assert_object(_get_top_block(0.0)).is_same(BlockRegistry.get_by_key(&"basalt"))
	assert_object(_get_top_block(INF)).is_same(BlockRegistry.get_by_key(&"magma"))

static func _get_top_block(crack_width: float) -> BlockType:
	var biome: VolcanicBiome = VolcanicBiome.new()
	biome.surface_block = BlockRegistry.get_by_key(&"basalt")
	biome.below_block = BlockRegistry.get_by_key(&"basalt")
	biome.magma_block = BlockRegistry.get_by_key(&"magma")
	biome.crack_noise = FastNoiseLite.new()
	biome.crack_width = crack_width
	biome.build_column_templates()
	var column: PackedByteArray = biome.get_column(SURFACE_HEIGHT, CHUNK_START_Y, 5, 5)
	return BlockRegistry.get_type(column[SURFACE_HEIGHT - 1 - CHUNK_START_Y + ChunkData.PAD_SIZE])
