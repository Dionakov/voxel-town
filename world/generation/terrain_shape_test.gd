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
				.is_between(TerrainShape.MIN_HEIGHT, TerrainShape.MAX_HEIGHT)


func test_every_grid_cell_has_a_biome() -> void:
	var grid: PackedInt32Array = BiomeRegistry.build_grid(TerrainShape.LANDFORM_COUNT, TerrainShape.CLIMATE_COUNT)
	assert_int(grid.size()).is_equal(TerrainShape.LANDFORM_COUNT * TerrainShape.CLIMATE_COUNT)
	assert_bool(grid.has(-1)).is_false()
