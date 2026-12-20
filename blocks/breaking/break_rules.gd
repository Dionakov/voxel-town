class_name BreakRules extends Object

const CANNOT_HARVEST_TIME_RATIO: float = 3.0

static func break_seconds(block: BlockType, tool: ToolStats) -> float:
	var time_to_break: float = block.get_hardness()
	if block.tool_kind == tool.kind:
		time_to_break /= tool.speed
	if not can_harvest(block, tool):
		time_to_break *= CANNOT_HARVEST_TIME_RATIO
	return time_to_break
		

static func can_harvest(block: BlockType, tool: ToolStats) -> bool:
	return not block.needs_tool or block.tool_kind == tool.kind


static func roll_drops(block: BlockType, tool: ToolStats, rng: RandomNumberGenerator) -> Array[ItemStack]:
	var stacks: Array[ItemStack] = []
	if not can_harvest(block, tool):
		return stacks
	for drop: Drop in block.drops:
		if rng.randf() >= drop.chance:
			continue
		var count: int = rng.randi_range(drop.min_count, drop.max_count)
		if count > 0:
			stacks.append(ItemStack.new(ItemRegistry.get_item(drop.item_id), count))
	return stacks
