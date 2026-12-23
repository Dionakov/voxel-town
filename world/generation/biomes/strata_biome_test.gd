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

func test_most_of_the_rise_between_two_terraces_is_one_cliff() -> void:
	var biome: StrataBiome = StrataBiome.new()
	biome.height_curve = Curve.new()
	biome.height_curve.min_value = 60.0
	biome.height_curve.max_value = 120.0
	biome.height_curve.add_point(Vector2(0, 60), 0, 60, Curve.TANGENT_LINEAR, Curve.TANGENT_LINEAR)
	biome.height_curve.add_point(Vector2(1, 120), 60, 0, Curve.TANGENT_LINEAR, Curve.TANGENT_LINEAR)
	# A tenth of the curve is one terrace of 6 blocks, and its cliff is in the middle.
	var below_cliff: float = biome.get_height(0.149, 0.0)
	var above_cliff: float = biome.get_height(0.151, 0.0)
	assert_float(above_cliff - below_cliff).is_equal_approx(biome.step_height * biome.cliff_ratio, 0.1)
	assert_float(below_cliff - biome.get_height(0.101, 0.0)).is_less(biome.step_height * (1.0 - biome.cliff_ratio))
