extends GdUnitTestSuite

const REMOVED: Vector3i = Vector3i(5, 5, 5)

var _map: ChunkMap

func before_test() -> void:
	_map = ChunkMap.new()
	_map.add(Vector3i.ZERO).loaded(ChunkData.filled_with(BlockRegistry.STONE_ID), null)

func test_removing_a_block_leaves_air() -> void:
	assert_bool(_map.remove_block(REMOVED)).is_true()
	assert_int(_map.get_block(REMOVED)).is_equal(BlockRegistry.AIR_ID)

func test_water_beside_or_above_fills_a_removed_block() -> void:
	for direction: Vector3i in [Vector3i.UP, Vector3i.LEFT, Vector3i.RIGHT, Vector3i.FORWARD, Vector3i.BACK]:
		before_test()
		_map.set_block(REMOVED + direction, BlockRegistry.WATER_ID)
		_map.remove_block(REMOVED)
		assert_int(_map.get_block(REMOVED)).append_failure_message("water towards %s" % direction).is_equal(BlockRegistry.WATER_ID)

func test_water_below_does_not_rise_into_a_removed_block() -> void:
	_map.set_block(REMOVED + Vector3i.DOWN, BlockRegistry.WATER_ID)
	_map.remove_block(REMOVED)
	assert_int(_map.get_block(REMOVED)).is_equal(BlockRegistry.AIR_ID)

func test_removing_a_block_that_is_not_loaded_fails() -> void:
	assert_bool(_map.remove_block(Vector3i(100, 5, 5))).is_false()
