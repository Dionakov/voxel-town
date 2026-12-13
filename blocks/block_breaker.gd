class_name BlockBreaker extends RefCounted

signal progress_changed(position: Vector3i, ratio: float)

var block_id: int = -1
var target: Vector3i
var elapsed_time: float
var target_time: float

@warning_ignore("shadowed_variable")
func update(delta: float, target: Vector3i, block_id: int, tool: ToolStats) -> bool:
	elapsed_time += delta

	## New target
	if self.block_id != block_id or self.target != target:
		self.block_id = block_id
		self.target = target
		self.elapsed_time = 0
		self.target_time = BreakRules.break_seconds(BlockRegistry.get_type(block_id), tool)

	if block_id != -1:
		progress_changed.emit(self.target, elapsed_time / target_time)
		return elapsed_time >= target_time

	return false
	

func reset() -> void:
	block_id = -1
	elapsed_time = 0
	progress_changed.emit(self.target, 0)
