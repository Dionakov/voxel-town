extends GdUnitTestSuite

const NONE = ToolStats.Kind.NONE
const PICKAXE = ToolStats.Kind.PICKAXE
const AXE = ToolStats.Kind.AXE
const SLOW = BreakRules.CANNOT_HARVEST_TIME_RATIO
const EPSILON = 0.0001


func test_break_seconds_and_can_harvest(hardness: float, block_kind: ToolStats.Kind, needs_tool: bool,
		tool_kind: ToolStats.Kind, speed: float, seconds: float, harvest: bool, test_parameters: Array = [
	# Blocks that need no tool: always harvestable, the right tool only speeds things up.
	[0.6, NONE, false, NONE, 1.0, 0.6, true], # hand on soft block
	[0.6, NONE, false, PICKAXE, 4.0, 0.6, true], # pickaxe on soft block is not faster
	[2.0, AXE, false, NONE, 1.0, 2.0, true], # hand on axe block
	[2.0, AXE, false, AXE, 2.0, 1.0, true], # axe on axe block is faster
	[2.0, AXE, false, PICKAXE, 4.0, 2.0, true], # pickaxe on axe block is not faster
	# Blocks that need a tool: the wrong tool is slowed down and drops nothing.
	[4.0, PICKAXE, true, NONE, 1.0, 4.0 * SLOW, false], # hand on tool-only block
	[4.0, PICKAXE, true, AXE, 2.0, 4.0 * SLOW, false], # wrong tool on tool-only block
	[4.0, PICKAXE, true, PICKAXE, 2.0, 2.0, true], # right tool on tool-only block
	[4.0, PICKAXE, true, PICKAXE, 4.0, 1.0, true], # faster right tool on tool-only block
]) -> void:
	var block: BlockType = _block(hardness, block_kind, needs_tool)
	var tool: ToolStats = _tool(tool_kind, speed)
	assert_float(BreakRules.break_seconds(block, tool)).is_equal_approx(seconds, EPSILON)
	assert_bool(BreakRules.can_harvest(block, tool)).is_equal(harvest)


func test_zero_hardness_breaks_instantly() -> void:
	var block: BlockType = _block(0.0, PICKAXE, true)
	assert_float(BreakRules.break_seconds(block, _tool(NONE, 1.0))).is_zero()
	assert_float(BreakRules.break_seconds(block, _tool(PICKAXE, 4.0))).is_zero()


func test_does_not_modify_inputs() -> void:
	var block: BlockType = _block(4.0, PICKAXE, true)
	var tool: ToolStats = _tool(AXE, 2.0)
	BreakRules.break_seconds(block, tool)
	BreakRules.can_harvest(block, tool)
	assert_float(block.hardness).is_equal(4.0)
	assert_float(tool.speed).is_equal(2.0)


func test_stone_by_hand_drops_nothing() -> void:
	var stone: BlockType = _block(4.0, PICKAXE, true, [_drop(&"stone", 1, 1, 1.0)])
	assert_array(_describe(BreakRules.roll_drops(stone, _tool(NONE, 1.0), _rng()))).is_empty()
	assert_array(_describe(BreakRules.roll_drops(stone, _tool(AXE, 2.0), _rng()))).is_empty()


func test_stone_with_pickaxe_drops_one_stone() -> void:
	var stone: BlockType = _block(4.0, PICKAXE, true, [_drop(&"stone", 1, 1, 1.0)])
	assert_array(_describe(BreakRules.roll_drops(stone, _tool(PICKAXE, 2.0), _rng()))).contains_exactly(["stone x1"])


func test_grass_drops_dirt() -> void:
	var grass: BlockType = BlockRegistry.get_type(BlockRegistry.GRASS_ID)
	assert_array(_describe(BreakRules.roll_drops(grass, _tool(NONE, 1.0), _rng()))).contains_exactly(["dirt x1"])


func test_leaves_drop_sticks_about_one_in_five() -> void:
	var leaves: BlockType = _block(0.2, NONE, false, [_drop(&"stick", 1, 1, 0.2)])
	var rng: RandomNumberGenerator = _rng()
	var sticks: int = 0
	for i: int in 1000:
		for stack: ItemStack in BreakRules.roll_drops(leaves, _tool(NONE, 1.0), rng):
			sticks += stack.count
	assert_int(sticks).is_between(160, 240)


func test_count_range_and_zero_count() -> void:
	var block: BlockType = _block(1.0, NONE, false, [_drop(&"dirt", 0, 3, 1.0)])
	var rng: RandomNumberGenerator = _rng()
	var seen: Dictionary[int, bool] = {}
	for i: int in 200:
		var stacks: Array[ItemStack] = BreakRules.roll_drops(block, _tool(NONE, 1.0), rng)
		seen[0 if stacks.is_empty() else stacks[0].count] = true
	assert_array(seen.keys()).append_failure_message("a count of 0 must give no stack") \
		.contains_exactly_in_any_order([0, 1, 2, 3])


func test_same_seed_same_rolls() -> void:
	var leaves: BlockType = _block(0.2, NONE, false, [_drop(&"stick", 1, 1, 0.2)])
	var first: Array[String] = []
	var second: Array[String] = []
	var rng_a: RandomNumberGenerator = _rng()
	var rng_b: RandomNumberGenerator = _rng()
	for i: int in 50:
		first.append(str(_describe(BreakRules.roll_drops(leaves, _tool(NONE, 1.0), rng_a))))
		second.append(str(_describe(BreakRules.roll_drops(leaves, _tool(NONE, 1.0), rng_b))))
	assert_array(second).contains_exactly(first)


func test_node_hardness_from_purity() -> void:
	assert_float(_node_block(ResourceNodeType.Purity.IMPURE).get_hardness()).is_equal(8.0)
	assert_float(_node_block(ResourceNodeType.Purity.NORMAL).get_hardness()).is_equal(4.0)
	assert_float(_node_block(ResourceNodeType.Purity.PURE).get_hardness()).is_equal(2.0)


# Design 11, decision 11: seconds per ore, so 2 s = 30 ore/min.
func test_node_cycle_seconds(file: String, stone_pickaxe_seconds: float, steel_pickaxe_seconds: float, test_parameters: Array = [
	["node_iron_impure.tres", 4.0, 2.0],
	["node_iron_normal.tres", 2.0, 1.0],
	["node_iron_pure.tres", 1.0, 0.5],
]) -> void:
	var node: BlockType = _registered(file)
	assert_float(BreakRules.break_seconds(node, _item_tool(&"stone_pickaxe"))).is_equal_approx(stone_pickaxe_seconds, EPSILON)
	assert_float(BreakRules.break_seconds(node, _item_tool(&"steel_pickaxe"))).is_equal_approx(steel_pickaxe_seconds, EPSILON)


func test_node_by_hand_drops_nothing() -> void:
	var node: BlockType = _registered("node_iron_normal.tres")
	assert_array(_describe(BreakRules.roll_drops(node, _hand(), _rng()))).is_empty()
	assert_array(_describe(BreakRules.roll_drops(node, _item_tool(&"stone_axe"), _rng()))).is_empty()
	assert_bool(BreakRules.can_harvest(node, _hand())).is_false()


func test_node_with_pickaxe_drops_one_ore(file: String, test_parameters: Array = [
	["node_iron_normal.tres"],
	["node_copper_pure.tres"],
	["node_coal_impure.tres"],
	["node_limestone_normal.tres"],
]) -> void:
	var node: BlockType = _registered(file)
	var ore: StringName = node.drops[0].item_id
	assert_array(_describe(BreakRules.roll_drops(node, _item_tool(&"stone_pickaxe"), _rng()))) \
		.contains_exactly(["%s x1" % ore])


func test_registered_anchors() -> void:
	var names: Dictionary[String, bool] = {}
	for type: BlockType in _anchors():
		names[type.name] = true
		var label: String = type.resource_path.get_file()
		assert_bool(type.needs_tool).append_failure_message(label + " needs a tool").is_true()
		assert_int(type.tool_kind).append_failure_message(label + " needs a pickaxe").is_equal(PICKAXE)
		_assert_unmeshed_node_part(type, label)
		assert_int(type.drops.size()).append_failure_message(label + " drops one thing").is_equal(1)
		var drop: Drop = type.drops[0]
		assert_array([drop.min_count, drop.max_count, drop.chance]).append_failure_message(label + " drops its ore once, always") \
			.contains_exactly([1, 1, 1.0])
		assert_object(ItemRegistry.get_item(drop.item_id).block).append_failure_message(label + " drops a non-block item").is_null()
	assert_int(_anchors().size()).is_equal(12)
	assert_int(names.size()).append_failure_message("anchor names are unique").is_equal(12)


func test_registered_filler() -> void:
	var filler: BlockType = BlockRegistry.get_type(BlockRegistry.NODE_FILLER_ID)
	_assert_unmeshed_node_part(filler, "filler")
	assert_array(filler.drops).is_empty()
	assert_object(filler.resource_node).is_null()
	assert_bool(BlockRegistry.is_node_part(BlockRegistry.STONE_ID)).append_failure_message("ordinary blocks are not node parts").is_false()


func _assert_unmeshed_node_part(type: BlockType, label: String) -> void:
	assert_bool(type.is_solid).append_failure_message(label + " is solid").is_true()
	assert_bool(type.is_opaque).append_failure_message(label + " is see-through").is_false()
	assert_bool(type.is_chunk_meshed).append_failure_message(label + " is not chunk-meshed").is_false()
	assert_bool(BlockRegistry.is_node_part(type.id)).append_failure_message(label + " is a node part").is_true()


func _anchors() -> Array[BlockType]:
	var anchors: Array[BlockType] = []
	for type: BlockType in BlockRegistry.block_types:
		if type.resource_node != null:
			anchors.append(type)
	return anchors


func _node_block(purity: ResourceNodeType.Purity) -> BlockType:
	var resource_node: ResourceNodeType = ResourceNodeType.new()
	resource_node.kind = &"iron"
	resource_node.purity = purity
	var block: BlockType = _block(0.0, PICKAXE, true, [_drop(&"iron_ore", 1, 1, 1.0)])
	block.resource_node = resource_node
	return block


func _registered(file: String) -> BlockType:
	for type: BlockType in BlockRegistry.block_types:
		if type.resource_path.get_file() == file:
			return type
	fail("no block type in %s" % file)
	return null


func _item_tool(item_id: StringName) -> ToolStats:
	return ItemRegistry.get_item(item_id).tool


func _hand() -> ToolStats:
	return load("res://items/tools/tool_hand.tres")


func _drop(item_id: StringName, min_count: int, max_count: int, chance: float) -> Drop:
	var drop: Drop = Drop.new()
	drop.item_id = item_id
	drop.min_count = min_count
	drop.max_count = max_count
	drop.chance = chance
	return drop


func _rng() -> RandomNumberGenerator:
	var rng: RandomNumberGenerator = RandomNumberGenerator.new()
	rng.seed = 12345
	return rng


func _describe(stacks: Array[ItemStack]) -> Array[String]:
	var descriptions: Array[String] = []
	for stack: ItemStack in stacks:
		descriptions.append("%s x%d" % [stack.item.id, stack.count])
	return descriptions


func _block(hardness: float, kind: ToolStats.Kind, needs_tool: bool, drops: Array[Drop] = []) -> BlockType:
	var block: BlockType = BlockType.new()
	block.hardness = hardness
	block.tool_kind = kind
	block.needs_tool = needs_tool
	block.drops = drops
	return block


func _tool(kind: ToolStats.Kind, speed: float) -> ToolStats:
	var tool: ToolStats = ToolStats.new()
	tool.kind = kind
	tool.speed = speed
	return tool
