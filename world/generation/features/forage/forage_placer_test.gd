extends GdUnitTestSuite

var _kinds_before: Array[ForageKind]

## One kind, in every cell of every biome.
func before_test() -> void:
	_kinds_before = ForagePlacer.kinds
	var kind: ForageKind = ForageKind.new()
	kind.block = BlockRegistry.get_by_key(&"tall_grass")
	kind.biomes.assign(BiomeRegistry.biomes.map(func(biome: BiomeDefinition) -> String: return biome.name))
	kind.patch_chance = 1.0
	kind.patch_radius = ForagePlacer.MAX_PATCH_RADIUS
	kind.density = 1.0
	ForagePlacer.kinds = [kind]

func after_test() -> void:
	ForagePlacer.kinds = _kinds_before

func test_two_chunks_agree_on_the_columns_they_share() -> void:
	var shape: TerrainShape = TerrainShape.new(1)
	var placer: ForagePlacer = ForagePlacer.new(1, shape)
	var west: ColumnPlan = ColumnPlan.new(Vector2i.ZERO, shape)
	var east: ColumnPlan = ColumnPlan.new(Vector2i(ChunkData.CHUNK_SIZE, 0), shape)
	placer.add_patches_to(west)
	placer.add_patches_to(east)
	assert_dict(west.ground_plants).is_not_empty()
	for z: int in ChunkData.coords_with_padding:
		for x_in_east: int in [-1, 0]:
			var in_west: bool = west.ground_plants.has(ColumnPlan.to_index(ChunkData.CHUNK_SIZE + x_in_east, z))
			var in_east: bool = east.ground_plants.has(ColumnPlan.to_index(x_in_east, z))
			assert_bool(in_west).append_failure_message("x %d, z %d" % [x_in_east, z]).is_equal(in_east)
