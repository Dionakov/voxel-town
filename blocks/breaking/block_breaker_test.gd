extends GdUnitTestSuite

const TICK: float = 1.0 / 60.0


## Design decision 11: ore per minute, whatever the tick length.
func test_node_cycles_per_minute(block_key: StringName, item_id: StringName, expected: int, test_parameters: Array = [
	[&"node_iron_impure", &"stone_pickaxe", 15],
	[&"node_iron_normal", &"stone_pickaxe", 30],
	[&"node_iron_pure", &"stone_pickaxe", 60],
	[&"node_iron_pure", &"steel_pickaxe", 120],
]) -> void:
	for tick: float in [TICK, 0.07]:
		var breaker: BlockBreaker = BlockBreaker.new()
		var cycles: int = 0
		# Half a tick more: the last cycle ends right on the minute.
		for step: int in ceili(60.0 / tick + 0.5):
			if breaker.update(tick, Vector3i.ZERO, BlockRegistry.get_by_key(block_key), ItemRegistry.get_item(item_id).tool):
				cycles += 1
				breaker.start_next_cycle()
		assert_int(cycles).append_failure_message("tick %.3f s" % tick).is_equal(expected)


func test_changing_target_starts_over() -> void:
	var breaker: BlockBreaker = BlockBreaker.new()
	var node: BlockType = BlockRegistry.get_by_key(&"node_iron_normal")
	var pickaxe: ToolStats = ItemRegistry.get_item(&"stone_pickaxe").tool
	breaker.update(1.0, Vector3i.ZERO, node, pickaxe)
	assert_float(breaker.get_ratio()).is_equal_approx(0.5, 0.001)
	breaker.update(0.5, Vector3i.ONE, node, pickaxe)
	assert_float(breaker.get_ratio()).is_equal_approx(0.25, 0.001)
