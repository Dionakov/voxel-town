extends GdUnitTestSuite

func test_a_patch_replaces_the_top_block_only() -> void:
	var canvas: ChunkCanvas = ChunkCanvas.new(ChunkData.filled_with(BlockRegistry.DIRT_ID).blocks.duplicate(), 0)
	var plan: ColumnPlan = ColumnPlan.new(Vector2i.ZERO, TerrainShape.new(1))
	var index: int = ColumnPlan.to_index(5, 5)
	plan.ground_patches = {index: BlockRegistry.STONE_ID}
	GroundPatchPlacer.new(1).draw(canvas, plan.heights[index] - 8, plan)
	assert_int(canvas.get_block(Vector3i(5, 8, 5))).is_equal(BlockRegistry.DIRT_ID)
	assert_int(canvas.get_block(Vector3i(5, 7, 5))).is_equal(BlockRegistry.STONE_ID)
	assert_int(canvas.get_block(Vector3i(5, 6, 5))).is_equal(BlockRegistry.DIRT_ID)
