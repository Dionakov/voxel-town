class_name BlockBreaker extends RefCounted

signal progress_changed(position: Vector3i, ratio: float, block_type: BlockType)

var block_type: BlockType
var target: Vector3i
var elapsed_time: float
var target_time: float

@warning_ignore("shadowed_variable")
func update(delta: float, target: Vector3i, block_id: int, tool: ToolStats) -> bool:
	elapsed_time += delta

	if not block_type:
		self.block_type = BlockRegistry.get_type(block_id)

	## New target
	if self.block_type.id != block_id or self.target != target:
		self.block_type = BlockRegistry.get_type(block_id)
		self.target = target
		self.elapsed_time = 0
		self.target_time = BreakRules.break_seconds(self.block_type, tool)

	if block_id != -1:
		progress_changed.emit(self.target, elapsed_time / target_time, block_type)
		return elapsed_time >= target_time

	return false
	

func reset() -> void:
	block_type = null
	elapsed_time = 0
	progress_changed.emit(self.target, 0, null)
