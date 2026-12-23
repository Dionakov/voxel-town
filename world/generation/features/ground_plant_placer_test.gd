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
