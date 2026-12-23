extends GdUnitTestSuite


func test_the_world_center_is_a_good_start() -> void:
	for noise_seed: int in range(60):
		var shape: TerrainShape = TerrainShape.new(noise_seed)
		assert_bool(shape.get_biome(0, 0).is_good_start).append_failure_message("seed %d" % noise_seed).is_true()


func test_heights_stay_within_bounds() -> void:
	for noise_seed: int in [1, 42, 3293283]:
		var shape: TerrainShape = TerrainShape.new(noise_seed)
		var rng: RandomNumberGenerator = RandomNumberGenerator.new()
		rng.seed = noise_seed
		for sample_index: int in 5000:
			var column: Vector2i = Vector2i(rng.randi_range(-20000, 20000), rng.randi_range(-20000, 20000))
			assert_int(shape.sample(column.x, column.y).x).append_failure_message("seed %d, column %s" % [noise_seed, column]) \
				.is_between(Terrain.MIN_SURFACE_HEIGHT, Terrain.MAX_SURFACE_HEIGHT)


func test_every_grid_cell_has_a_biome() -> void:
	var grid: PackedInt32Array = BiomeRegistry.build_grid(Terrain.LANDFORM_COUNT, Terrain.CLIMATE_COUNT)
	assert_int(grid.size()).is_equal(Terrain.LANDFORM_COUNT * Terrain.CLIMATE_COUNT)
	assert_bool(grid.has(-1)).is_false()


func test_low_ground_is_flooded_up_to_the_water_level() -> void:
	var generator: TerrainGenerator = TerrainGenerator.new(42)
	var water_layer: int = floori(Terrain.WATER_LEVEL / float(ChunkData.CHUNK_SIZE))
	var flooded_count: int = 0
	for chunk_x: int in range(-60, 60, 4):
		var chunk_position: Vector3i = Vector3i(chunk_x, water_layer, 0)
		var data: ChunkData = generator.generate(chunk_position)
		for x: int in ChunkData.CHUNK_SIZE:
			var surface: Vector3i = Vector3i(x, posmod(Terrain.WATER_LEVEL - 1, ChunkData.CHUNK_SIZE), 0)
			var block: Vector3i = WorldCoords.chunk_to_block(chunk_position) + surface
			if generator.get_surface_height(block.x, block.z) >= Terrain.WATER_LEVEL:
				continue
			var block_id: int = data.get_block(surface)
			if BlockRegistry.is_node_part(block_id):
				continue
			flooded_count += 1
			assert_array([BlockRegistry.WATER_ID, BlockRegistry.ICE_ID]).contains([block_id])
	assert_int(flooded_count).is_greater(0)


func test_there_is_wood_near_the_start() -> void:
	for noise_seed: int in range(20):
		var shape: TerrainShape = TerrainShape.new(noise_seed)
		var is_wood_found: bool = range(8).any(func(step: int) -> bool:
			var column: Vector2i = Vector2i(Vector2.from_angle(step * TAU / 8.0) * Terrain.START_VARIETY_RADIUS)
			return shape.get_biome(column.x, column.y).tree_density >= Terrain.WOODED_TREE_DENSITY)
		assert_bool(is_wood_found).append_failure_message("seed %d" % noise_seed).is_true()
