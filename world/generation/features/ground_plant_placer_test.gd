extends GdUnitTestSuite

func test_each_plant_takes_its_share_of_the_roll() -> void:
	var tall_grass: BlockType = BlockRegistry.get_by_key(&"tall_grass")
	var leaves: BlockType = BlockRegistry.get_type(BlockRegistry.LEAVES_ID)
	var biome: BiomeDefinition = BiomeDefinition.new()
	biome.ground_plants = {tall_grass: 0.3, leaves: 0.1}
	assert_object(GroundPlantPlacer._pick_ground_plant_or_null(biome, 0.0)).is_same(tall_grass)
	assert_object(GroundPlantPlacer._pick_ground_plant_or_null(biome, 0.29)).is_same(tall_grass)
	assert_object(GroundPlantPlacer._pick_ground_plant_or_null(biome, 0.31)).is_same(leaves)
	assert_object(GroundPlantPlacer._pick_ground_plant_or_null(biome, 0.41)).is_null()

func test_a_bank_is_dry_or_flush_ground_beside_lower_water() -> void:
	var plan: ColumnPlan = ColumnPlan.new(Vector2i.ZERO, TerrainShape.new(1))
	plan.heights.fill(Terrain.WATER_LEVEL)
	plan.heights[ColumnPlan.to_index(5, 5)] = Terrain.WATER_LEVEL - 1
	assert_bool(GroundPlantPlacer._is_next_to_water(plan, ColumnPlan.to_index(6, 5))).is_true()
	assert_bool(GroundPlantPlacer._is_next_to_water(plan, ColumnPlan.to_index(5, 4))).is_true()
	assert_bool(GroundPlantPlacer._is_next_to_water(plan, ColumnPlan.to_index(5, 5))).is_false()
	assert_bool(GroundPlantPlacer._is_next_to_water(plan, ColumnPlan.to_index(8, 5))).is_false()

func test_high_ground_beside_water_is_no_bank() -> void:
	var plan: ColumnPlan = ColumnPlan.new(Vector2i.ZERO, TerrainShape.new(1))
	plan.heights.fill(Terrain.WATER_LEVEL + 2)
	plan.heights[ColumnPlan.to_index(5, 5)] = Terrain.WATER_LEVEL - 1
	assert_bool(GroundPlantPlacer._is_next_to_water(plan, ColumnPlan.to_index(6, 5))).is_false()
