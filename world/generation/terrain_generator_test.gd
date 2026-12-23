extends GdUnitTestSuite

const BED_HEIGHT: int = Terrain.WATER_LEVEL - 3
const CHUNK_START_Y: int = Terrain.WATER_LEVEL - 8

func test_water_lies_between_the_bed_and_the_water_level() -> void:
	var column: PackedByteArray = _add_water(false)
	assert_int(_get_block(column, BED_HEIGHT - 1)).is_equal(BlockRegistry.STONE_ID)
	for y: int in range(BED_HEIGHT, Terrain.WATER_LEVEL):
		assert_int(_get_block(column, y)).is_equal(BlockRegistry.WATER_ID)
	assert_int(_get_block(column, Terrain.WATER_LEVEL)).is_equal(BlockRegistry.AIR_ID)

func test_only_the_top_of_the_water_freezes() -> void:
	var column: PackedByteArray = _add_water(true)
	assert_int(_get_block(column, Terrain.WATER_LEVEL - 1)).is_equal(BlockRegistry.ICE_ID)
	assert_int(_get_block(column, Terrain.WATER_LEVEL - 2)).is_equal(BlockRegistry.WATER_ID)

static func _add_water(is_frozen: bool) -> PackedByteArray:
	var column: PackedByteArray = PackedByteArray()
	column.resize(ChunkData.DATA_SIZE)
	TerrainGenerator._add_water(column, 0, BED_HEIGHT, CHUNK_START_Y, BlockRegistry.STONE_ID, is_frozen)
	return column

static func _get_block(column: PackedByteArray, y: int) -> int:
	return column[y - CHUNK_START_Y + ChunkData.PAD_SIZE]

func test_the_mixed_layer_joins_the_stone_above_and_the_deep_stone_below() -> void:
	var mixed: ChunkData = TerrainGenerator._get_solid_chunk(Terrain.DEEP_STONE_CHUNK_Y)
	for x: int in ChunkData.coords_with_padding:
		for z: int in ChunkData.coords_with_padding:
			assert_int(mixed.get_block(Vector3i(x, ChunkData.CHUNK_SIZE, z))).is_equal(BlockRegistry.STONE_ID)
			assert_int(mixed.get_block(Vector3i(x, -1, z))).is_equal(TerrainGenerator.DEEP_STONE.get_id())
	assert_object(TerrainGenerator._get_solid_chunk(Terrain.DEEP_STONE_CHUNK_Y + 1)).is_same(TerrainGenerator.stone_chunk)
	assert_object(TerrainGenerator._get_solid_chunk(Terrain.DEEP_STONE_CHUNK_Y - 1)).is_same(TerrainGenerator.deep_stone_chunk)
