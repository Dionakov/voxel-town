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


static func _block(hardness: float, kind: ToolStats.Kind, needs_tool: bool) -> BlockType:
	var block: BlockType = BlockType.new()
	block.hardness = hardness
	block.tool_kind = kind
	block.needs_tool = needs_tool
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
