extends GdUnitTestSuite

func test_only_glowing_blocks_carry_the_glow_flag() -> void:
	var layers: PackedInt32Array = BlockRegistry.get_face_layer_table()
	for type: BlockType in BlockRegistry.block_types:
		var is_flagged: bool = layers[type.id * BlockRegistry.FACE_COUNT] >= BlockRegistry.GLOW_FLAG
		assert_bool(is_flagged).append_failure_message(type.name).is_equal(type.glows)
	assert_bool(BlockRegistry.get_by_key(&"magma").glows).is_true()
