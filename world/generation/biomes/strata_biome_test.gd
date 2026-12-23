extends GdUnitTestSuite

const CHUNK_START_Y: int = 80

func test_layers_run_level_under_ground_of_different_heights() -> void:
	var biome: StrataBiome = StrataBiome.new()
	biome.surface_block = BlockRegistry.get_by_key(&"red_sand")
	biome.below_block = BlockRegistry.get_by_key(&"red_sand")
	biome.build_column_templates()
	var low: PackedByteArray = biome.get_column(CHUNK_START_Y + 10, CHUNK_START_Y, 0, 0)
	var high: PackedByteArray = biome.get_column(CHUNK_START_Y + 15, CHUNK_START_Y, 0, 0)
	var rock: PackedByteArray = low.slice(0, 9 + ChunkData.PAD_SIZE)
	assert_array(rock).is_equal(high.slice(0, 9 + ChunkData.PAD_SIZE))
	assert_bool(rock.has(BlockRegistry.get_by_key(&"red_rock").id)).is_true()
	assert_bool(rock.has(BlockRegistry.get_by_key(&"terracotta").id)).is_true()
