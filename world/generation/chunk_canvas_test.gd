extends GdUnitTestSuite

const INSIDE: Vector3i = Vector3i(5, 5, 5)
const IN_PADDING: Vector3i = Vector3i(-1, 5, 5)

var _canvas: ChunkCanvas

func before_test() -> void:
	_canvas = ChunkCanvas.new(ChunkData.filled_with(BlockRegistry.AIR_ID).blocks.duplicate(), ChunkData.CHUNK_BLOCK_COUNT)

func test_counts_the_air_of_the_chunk_but_not_of_the_padding() -> void:
	_canvas.put_over_air(INSIDE, BlockRegistry.STONE_ID)
	_canvas.put_over_air(IN_PADDING, BlockRegistry.STONE_ID)
	assert_int(_canvas.get_block(IN_PADDING)).is_equal(BlockRegistry.STONE_ID)
	assert_int(_canvas.air_count).is_equal(ChunkData.CHUNK_BLOCK_COUNT - 1)

func test_put_over_air_keeps_solid_ground() -> void:
	_canvas.put_over_air(INSIDE, BlockRegistry.STONE_ID)
	_canvas.put_over_air(INSIDE, BlockRegistry.LOG_ID)
	assert_int(_canvas.get_block(INSIDE)).is_equal(BlockRegistry.STONE_ID)

func test_a_trunk_goes_through_leaves_but_leaves_dont_cover_a_trunk() -> void:
	_canvas.put_over_air(INSIDE, BlockRegistry.LEAVES_ID)
	_canvas.put_over_air(INSIDE, BlockRegistry.LOG_ID)
	assert_int(_canvas.get_block(INSIDE)).is_equal(BlockRegistry.LOG_ID)
	_canvas.put_over_air(INSIDE, BlockRegistry.LEAVES_ID)
	assert_int(_canvas.get_block(INSIDE)).is_equal(BlockRegistry.LOG_ID)

func test_an_opaque_block_replaces_any_see_through_one() -> void:
	var tall_grass_id: int = BlockRegistry.get_by_key(&"tall_grass").id
	_canvas.put_over_air(INSIDE, tall_grass_id)
	_canvas.put_over_air(INSIDE, BlockRegistry.LEAVES_ID)
	assert_int(_canvas.get_block(INSIDE)).is_equal(tall_grass_id)
	_canvas.put_over_air(INSIDE, BlockRegistry.STONE_ID)
	assert_int(_canvas.get_block(INSIDE)).is_equal(BlockRegistry.STONE_ID)

func test_replace_rock_changes_opaque_blocks_only() -> void:
	_canvas.replace_rock(INSIDE, BlockRegistry.STONE_ID)
	assert_int(_canvas.get_block(INSIDE)).is_equal(BlockRegistry.AIR_ID)
	_canvas.put_over_air(INSIDE, BlockRegistry.DIRT_ID)
	_canvas.replace_rock(INSIDE, BlockRegistry.STONE_ID)
	assert_int(_canvas.get_block(INSIDE)).is_equal(BlockRegistry.STONE_ID)

func test_replace_rock_keeps_resource_nodes() -> void:
	_canvas.force_put(INSIDE, BlockRegistry.NODE_FILLER_ID)
	_canvas.replace_rock(INSIDE, BlockRegistry.STONE_ID)
	assert_int(_canvas.get_block(INSIDE)).is_equal(BlockRegistry.NODE_FILLER_ID)

func test_writes_outside_the_stored_blocks_are_dropped() -> void:
	_canvas.put_over_air(Vector3i(17, 5, 5), BlockRegistry.STONE_ID)
	assert_int(_canvas.air_count).is_equal(ChunkData.CHUNK_BLOCK_COUNT)

func test_dig_leaves_air_and_counts_it_but_keeps_resource_nodes() -> void:
	_canvas.put_over_air(INSIDE, BlockRegistry.STONE_ID)
	_canvas.dig(INSIDE)
	_canvas.dig(INSIDE)
	assert_int(_canvas.get_block(INSIDE)).is_equal(BlockRegistry.AIR_ID)
	assert_int(_canvas.air_count).is_equal(ChunkData.CHUNK_BLOCK_COUNT)
	_canvas.force_put(INSIDE, BlockRegistry.NODE_FILLER_ID)
	_canvas.dig(INSIDE)
	assert_int(_canvas.get_block(INSIDE)).is_equal(BlockRegistry.NODE_FILLER_ID)

func test_replace_writes_blocks_or_air_but_keeps_resource_nodes() -> void:
	_canvas.replace(INSIDE, BlockRegistry.STONE_ID)
	assert_int(_canvas.get_block(INSIDE)).is_equal(BlockRegistry.STONE_ID)
	_canvas.replace(INSIDE, BlockRegistry.AIR_ID)
	assert_int(_canvas.get_block(INSIDE)).is_equal(BlockRegistry.AIR_ID)
	assert_int(_canvas.air_count).is_equal(ChunkData.CHUNK_BLOCK_COUNT)
	_canvas.force_put(INSIDE, BlockRegistry.NODE_FILLER_ID)
	_canvas.replace(INSIDE, BlockRegistry.STONE_ID)
	assert_int(_canvas.get_block(INSIDE)).is_equal(BlockRegistry.NODE_FILLER_ID)
