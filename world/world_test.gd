extends GdUnitTestSuite


func test_world_to_block(world_position: Vector3, expected: Vector3i, test_parameters: Array = [
	[Vector3(2.25, 1.5, 0.5), Vector3i(2, 1, 0)], # positive values
	[Vector3(-2.25, 1.5, 0.5), Vector3i(-3, 1, 0)], # negative values
	[Vector3(-2, 1, 0), Vector3i(-2, 1, 0)], # whole values
	[Vector3(-0.3, 4.9, 0.0), Vector3i(-1, 4, 0)], # 2.2 table: just below zero
]) -> void:
	assert_vector(WorldCoords.world_to_block(world_position)).is_equal(expected)


func test_block_to_chunk_and_local(block: Vector3i, chunk: Vector3i, local: Vector3i, test_parameters: Array = [
	[Vector3i(0, 0, 0), Vector3i(0, 0, 0), Vector3i(0, 0, 0)], # origin
	[Vector3i(15, 15, 15), Vector3i(0, 0, 0), Vector3i(15, 15, 15)], # last block of chunk 0
	[Vector3i(16, 0, 0), Vector3i(1, 0, 0), Vector3i(0, 0, 0)], # first block of chunk 1
	[Vector3i(-1, 4, 0), Vector3i(-1, 0, 0), Vector3i(15, 4, 0)], # just below zero
	[Vector3i(-16, 0, 0), Vector3i(-1, 0, 0), Vector3i(0, 0, 0)], # first block of chunk -1
	[Vector3i(-17, -1, 33), Vector3i(-2, -1, 2), Vector3i(15, 15, 1)], # last block of chunk -2
]) -> void:
	assert_vector(WorldCoords.block_to_chunk(block)).append_failure_message("chunk").is_equal(chunk)
	assert_vector(WorldCoords.block_to_local(block)).append_failure_message("local").is_equal(local)
	assert_vector(WorldCoords.chunk_to_block(chunk) + local).append_failure_message("round trip").is_equal(block)
