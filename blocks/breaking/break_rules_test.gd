@tool
extends EditorScript

const NONE = ToolStats.Kind.NONE
const PICKAXE = ToolStats.Kind.PICKAXE
const AXE = ToolStats.Kind.AXE
const SLOW = BreakRules.CANNOT_HARVEST_TIME_RATIO

static var _failures: int = 0


func _run() -> void:
	var failures: int = run_all()
	print("BreakRules tests: %s" % ("all passed" if failures == 0 else "%d failed" % failures))


static func run_all() -> int:
	_failures = 0
	for test_case: Dictionary in _cases():
		_run_test(test_case["name"], _test_case.bind(test_case))
	_run_test("_test_zero_hardness_breaks_instantly", _test_zero_hardness_breaks_instantly)
	_run_test("_test_does_not_modify_inputs", _test_does_not_modify_inputs)
	_run_test("_test_stone_by_hand_drops_nothing", _test_stone_by_hand_drops_nothing)
	_run_test("_test_stone_with_pickaxe_drops_one_stone", _test_stone_with_pickaxe_drops_one_stone)
	_run_test("_test_grass_drops_dirt", _test_grass_drops_dirt)
	_run_test("_test_leaves_drop_sticks_about_one_in_five", _test_leaves_drop_sticks_about_one_in_five)
	_run_test("_test_count_range_and_zero_count", _test_count_range_and_zero_count)
	_run_test("_test_same_seed_same_rolls", _test_same_seed_same_rolls)
	_run_test("_test_node_hardness_from_purity", _test_node_hardness_from_purity)
	_run_test("_test_node_cycle_seconds", _test_node_cycle_seconds)
	_run_test("_test_node_by_hand_drops_nothing", _test_node_by_hand_drops_nothing)
	_run_test("_test_node_with_pickaxe_drops_one_ore", _test_node_with_pickaxe_drops_one_ore)
	_run_test("_test_registered_anchors", _test_registered_anchors)
	_run_test("_test_registered_filler", _test_registered_filler)
	return _failures


# Each case: block (hardness, tool_kind, needs_tool) + tool (kind, speed)
# -> expected break_seconds and can_harvest.
static func _cases() -> Array[Dictionary]:
	return [
		# Blocks that need no tool: always harvestable, the right tool only speeds things up.
		{"name": "hand on soft block", "hardness": 0.6, "block_kind": NONE, "needs_tool": false,
			"tool_kind": NONE, "speed": 1.0, "seconds": 0.6, "harvest": true},
		{"name": "pickaxe on soft block is not faster", "hardness": 0.6, "block_kind": NONE, "needs_tool": false,
			"tool_kind": PICKAXE, "speed": 4.0, "seconds": 0.6, "harvest": true},
		{"name": "hand on axe block", "hardness": 2.0, "block_kind": AXE, "needs_tool": false,
			"tool_kind": NONE, "speed": 1.0, "seconds": 2.0, "harvest": true},
		{"name": "axe on axe block is faster", "hardness": 2.0, "block_kind": AXE, "needs_tool": false,
			"tool_kind": AXE, "speed": 2.0, "seconds": 1.0, "harvest": true},
		{"name": "pickaxe on axe block is not faster", "hardness": 2.0, "block_kind": AXE, "needs_tool": false,
			"tool_kind": PICKAXE, "speed": 4.0, "seconds": 2.0, "harvest": true},
		# Blocks that need a tool: the wrong tool is slowed down and drops nothing.
		{"name": "hand on tool-only block", "hardness": 4.0, "block_kind": PICKAXE, "needs_tool": true,
			"tool_kind": NONE, "speed": 1.0, "seconds": 4.0 * SLOW, "harvest": false},
		{"name": "wrong tool on tool-only block", "hardness": 4.0, "block_kind": PICKAXE, "needs_tool": true,
			"tool_kind": AXE, "speed": 2.0, "seconds": 4.0 * SLOW, "harvest": false},
		{"name": "right tool on tool-only block", "hardness": 4.0, "block_kind": PICKAXE, "needs_tool": true,
			"tool_kind": PICKAXE, "speed": 2.0, "seconds": 2.0, "harvest": true},
		{"name": "faster right tool on tool-only block", "hardness": 4.0, "block_kind": PICKAXE, "needs_tool": true,
			"tool_kind": PICKAXE, "speed": 4.0, "seconds": 1.0, "harvest": true},
	]


static func _test_case(test_case: Dictionary) -> bool:
	var block: BlockType = _block(test_case["hardness"], test_case["block_kind"], test_case["needs_tool"])
	var tool: ToolStats = _tool(test_case["tool_kind"], test_case["speed"])
	_check_float(test_case["name"] + " (seconds)", test_case["seconds"], BreakRules.break_seconds(block, tool))
	_check(test_case["name"] + " (can_harvest)", test_case["harvest"], BreakRules.can_harvest(block, tool))
	return true


static func _test_zero_hardness_breaks_instantly() -> bool:
	var block: BlockType = _block(0.0, PICKAXE, true)
	_check_float("zero hardness with hand", 0.0, BreakRules.break_seconds(block, _tool(NONE, 1.0)))
	_check_float("zero hardness with right tool", 0.0, BreakRules.break_seconds(block, _tool(PICKAXE, 4.0)))
	return true


static func _test_does_not_modify_inputs() -> bool:
	var block: BlockType = _block(4.0, PICKAXE, true)
	var tool: ToolStats = _tool(AXE, 2.0)
	BreakRules.break_seconds(block, tool)
	BreakRules.can_harvest(block, tool)
	_check_float("block hardness unchanged", 4.0, block.hardness)
	_check_float("tool speed unchanged", 2.0, tool.speed)
	return true


static func _test_stone_by_hand_drops_nothing() -> bool:
	var stone: BlockType = _block(4.0, PICKAXE, true, [_drop(&"stone", 1, 1, 1.0)])
	_check("stone by hand", [], _describe(BreakRules.roll_drops(stone, _tool(NONE, 1.0), _rng())))
	_check("stone with an axe", [], _describe(BreakRules.roll_drops(stone, _tool(AXE, 2.0), _rng())))
	return true


static func _test_stone_with_pickaxe_drops_one_stone() -> bool:
	var stone: BlockType = _block(4.0, PICKAXE, true, [_drop(&"stone", 1, 1, 1.0)])
	_check("stone with a pickaxe", ["stone x1"], _describe(BreakRules.roll_drops(stone, _tool(PICKAXE, 2.0), _rng())))
	return true


static func _test_grass_drops_dirt() -> bool:
	var grass: BlockType = BlockRegistry.get_type(ChunkData.GRASS_ID)
	_check("grass by hand", ["dirt x1"], _describe(BreakRules.roll_drops(grass, _tool(NONE, 1.0), _rng())))
	return true


static func _test_leaves_drop_sticks_about_one_in_five() -> bool:
	var leaves: BlockType = _block(0.2, NONE, false, [_drop(&"stick", 1, 1, 0.2)])
	var rng: RandomNumberGenerator = _rng()
	var sticks: int = 0
	for i: int in 1000:
		for stack: ItemStack in BreakRules.roll_drops(leaves, _tool(NONE, 1.0), rng):
			sticks += stack.count
	_check("about 200 sticks in 1000 leaves (got %d)" % sticks, true, sticks >= 160 and sticks <= 240)
	return true


static func _test_count_range_and_zero_count() -> bool:
	var block: BlockType = _block(1.0, NONE, false, [_drop(&"dirt", 0, 3, 1.0)])
	var rng: RandomNumberGenerator = _rng()
	var seen: Dictionary[int, bool] = {}
	for i: int in 200:
		var stacks: Array[ItemStack] = BreakRules.roll_drops(block, _tool(NONE, 1.0), rng)
		seen[0 if stacks.is_empty() else stacks[0].count] = true
	var counts: Array[int] = seen.keys()
	counts.sort()
	_check("counts 0..3 all rolled, a 0 gives no stack", [0, 1, 2, 3], counts)
	return true


static func _test_same_seed_same_rolls() -> bool:
	var leaves: BlockType = _block(0.2, NONE, false, [_drop(&"stick", 1, 1, 0.2)])
	var first: Array[String] = []
	var second: Array[String] = []
	var rng_a: RandomNumberGenerator = _rng()
	var rng_b: RandomNumberGenerator = _rng()
	for i: int in 50:
		first.append(str(_describe(BreakRules.roll_drops(leaves, _tool(NONE, 1.0), rng_a))))
		second.append(str(_describe(BreakRules.roll_drops(leaves, _tool(NONE, 1.0), rng_b))))
	_check("same seed, same rolls", first, second)
	return true


static func _test_node_hardness_from_purity() -> bool:
	_check_float("impure node hardness", 8.0, _node_block(ResourceNodeType.Purity.IMPURE).hardness)
	_check_float("normal node hardness", 4.0, _node_block(ResourceNodeType.Purity.NORMAL).hardness)
	_check_float("pure node hardness", 2.0, _node_block(ResourceNodeType.Purity.PURE).hardness)
	return true


# Design 11, decision 11: seconds per ore, so 2 s = 30 ore/min.
static func _test_node_cycle_seconds() -> bool:
	var stone_pickaxe: ToolStats = _item_tool("stone_pickaxe")
	var steel_pickaxe: ToolStats = _item_tool("steel_pickaxe")
	var expected: Dictionary[String, Array] = {
		"node_iron_impure.tres": [4.0, 2.0],
		"node_iron_normal.tres": [2.0, 1.0],
		"node_iron_pure.tres": [1.0, 0.5],
	}
	for file: String in expected:
		var node: BlockType = _registered(file)
		_check_float(file + " with a stone pickaxe", expected[file][0], BreakRules.break_seconds(node, stone_pickaxe))
		_check_float(file + " with a steel pickaxe", expected[file][1], BreakRules.break_seconds(node, steel_pickaxe))
	return true


static func _test_node_by_hand_drops_nothing() -> bool:
	var node: BlockType = _registered("node_iron_normal.tres")
	_check("node by hand", [], _describe(BreakRules.roll_drops(node, _hand(), _rng())))
	_check("node with an axe", [], _describe(BreakRules.roll_drops(node, _item_tool("stone_axe"), _rng())))
	_check("node by hand cannot harvest", false, BreakRules.can_harvest(node, _hand()))
	return true


static func _test_node_with_pickaxe_drops_one_ore() -> bool:
	var rng: RandomNumberGenerator = _rng()
	for file: String in ["node_iron_normal.tres", "node_copper_pure.tres", "node_coal_impure.tres", "node_limestone_normal.tres"]:
		var node: BlockType = _registered(file)
		var ore: StringName = node.drops[0].item_id
		_check(file + " with a pickaxe", ["%s x1" % ore], _describe(BreakRules.roll_drops(node, _item_tool("stone_pickaxe"), rng)))
	return true


static func _test_registered_anchors() -> bool:
	var anchors: Array[BlockType] = []
	var names: Dictionary[String, bool] = {}
	for type: BlockType in BlockRegistry.block_types:
		if type.resource_node == null:
			continue
		anchors.append(type)
		names[type.name] = true
		var label: String = type.resource_path.get_file()
		_check_float(label + " hardness from purity", type.resource_node.hardness(), type.hardness)
		_check(label + " needs a pickaxe", [true, PICKAXE], [type.needs_tool, type.tool_kind])
		_check(label + " is a solid, see-through, unmeshed node part", [true, false, false, true],
			[type.is_solid, type.is_opaque, type.is_chunk_meshed, BlockRegistry.is_node_part(type.id)])
		_check(label + " drops its ore once, always", [1, 1, 1, 1.0],
			[type.drops.size(), type.drops[0].min_count, type.drops[0].max_count, type.drops[0].chance])
		_check(label + " drops a non-block item", true, ItemRegistry.get_item(type.drops[0].item_id).block == null)
	_check("12 anchors", 12, anchors.size())
	_check("anchor names are unique", 12, names.size())
	return true


static func _test_registered_filler() -> bool:
	var filler: BlockType = BlockRegistry.get_type(ChunkData.NODE_FILLER_ID)
	_check("filler is a solid, see-through, unmeshed node part", [true, false, false, true],
		[filler.is_solid, filler.is_opaque, filler.is_chunk_meshed, BlockRegistry.is_node_part(filler.id)])
	_check("filler has no drops and no resource", [0, null], [filler.drops.size(), filler.resource_node])
	_check("ordinary blocks are not node parts", false, BlockRegistry.is_node_part(ChunkData.STONE_ID))
	return true


static func _node_block(purity: ResourceNodeType.Purity) -> BlockType:
	var resource_node: ResourceNodeType = ResourceNodeType.new()
	resource_node.kind = &"iron"
	resource_node.purity = purity
	var block: BlockType = _block(resource_node.hardness(), PICKAXE, true, [_drop(&"iron_ore", 1, 1, 1.0)])
	block.resource_node = resource_node
	return block


static func _registered(file: String) -> BlockType:
	for type: BlockType in BlockRegistry.block_types:
		if type.resource_path.get_file() == file:
			return type
	_fail("_registered", "no block type in %s" % file)
	return null


static func _item_tool(item_id: StringName) -> ToolStats:
	return ItemRegistry.get_item(item_id).tool


static func _hand() -> ToolStats:
	return load("res://items/tools/tool_hand.tres")


static func _drop(item_id: StringName, min_count: int, max_count: int, chance: float) -> Drop:
	var drop: Drop = Drop.new()
	drop.item_id = item_id
	drop.min_count = min_count
	drop.max_count = max_count
	drop.chance = chance
	return drop


static func _rng() -> RandomNumberGenerator:
	var rng: RandomNumberGenerator = RandomNumberGenerator.new()
	rng.seed = 12345
	return rng


static func _describe(stacks: Array[ItemStack]) -> Array[String]:
	var descriptions: Array[String] = []
	for stack: ItemStack in stacks:
		descriptions.append("%s x%d" % [stack.item.id, stack.count])
	return descriptions


static func _block(hardness: float, kind: ToolStats.Kind, needs_tool: bool, drops: Array[Drop] = []) -> BlockType:
	var block: BlockType = BlockType.new()
	block.hardness = hardness
	block.tool_kind = kind
	block.needs_tool = needs_tool
	block.drops = drops
	return block


static func _tool(kind: ToolStats.Kind, speed: float) -> ToolStats:
	var tool: ToolStats = ToolStats.new()
	tool.kind = kind
	tool.speed = speed
	return tool


static func _run_test(test_name: String, test: Callable) -> void:
	if test.call() != true:
		_fail(test_name, "did not finish (script error)")


static func _check(test_name: String, expected: Variant, actual: Variant) -> void:
	if actual == expected:
		print("SUCCESS [%s]" % test_name)
	else:
		_fail(test_name, "expected %s but got %s" % [expected, actual])


static func _check_float(test_name: String, expected: float, actual: float) -> void:
	if is_equal_approx(actual, expected):
		print("SUCCESS [%s]" % test_name)
	else:
		_fail(test_name, "expected %s but got %s" % [expected, actual])


static func _fail(test_name: String, reason: String) -> void:
	_failures += 1
	printerr("FAILURE [%s]: %s" % [test_name, reason])
