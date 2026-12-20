extends GdUnitTestSuite


func test_items_are_registered() -> void:
	assert_dict(ItemRegistry.items).is_not_empty()


func test_every_item_is_complete() -> void:
	for item: ItemDefinition in ItemRegistry.items.values():
		var label: String = item.resource_path.get_file()
		assert_str(item.display_name).append_failure_message(label).is_not_empty()
		assert_int(item.max_stack).append_failure_message(label).is_greater_equal(1)
		assert_object(item.mesh).append_failure_message(label + " has a mesh").is_not_null()
		if item.block == null:
			assert_object(item.icon).append_failure_message(label + " needs an icon: it isn't a block").is_not_null()


func test_every_drop_is_a_registered_item_with_valid_counts() -> void:
	for block: BlockType in BlockRegistry.block_types:
		for drop: Drop in block.drops:
			var label: String = "%s drops %s" % [block.key, drop.item_id]
			var item: ItemDefinition = ItemRegistry.get_item(drop.item_id)
			assert_object(item).append_failure_message(label + ": no such item").is_not_null()
			if item == null:
				continue
			assert_int(drop.min_count).append_failure_message(label).is_between(0, drop.max_count)
			assert_int(drop.max_count).append_failure_message(label + ": above max_stack").is_less_equal(item.max_stack)
			assert_float(drop.chance).append_failure_message(label).is_between(0.0, 1.0)
