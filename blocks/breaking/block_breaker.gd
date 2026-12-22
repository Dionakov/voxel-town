class_name BlockBreaker extends RefCounted

signal progress_changed(position: Vector3i, ratio: float, block_type: BlockType)

var _block_type: BlockType
var _target: Vector3i
var _tool: ToolStats
var _elapsed_seconds: float = 0.0
var _break_seconds: float = 0.0

## Returns true once the block is broken. Starts over when the target, its block or the tool changes.
func update(delta: float, target: Vector3i, block_type: BlockType, tool: ToolStats) -> bool:
	if block_type != _block_type or target != _target or tool != _tool:
		_block_type = block_type
		_target = target
		_tool = tool
		_elapsed_seconds = 0.0
		_break_seconds = BreakRules.break_seconds(block_type, tool)
	_elapsed_seconds += delta
	progress_changed.emit(_target, get_ratio(), _block_type)
	return _elapsed_seconds >= _break_seconds

## 0..1, how far the current block or cycle is.
func get_ratio() -> float:
	return 1.0 if _break_seconds <= 0.0 else minf(_elapsed_seconds / _break_seconds, 1.0)

## Same target, next cycle (resource nodes). Keeps the time past the end of the last one, so the
## rate doesn't depend on the tick length.
func start_next_cycle() -> void:
	_elapsed_seconds = maxf(_elapsed_seconds - _break_seconds, 0.0)

func reset() -> void:
	if _block_type == null:
		return
	_block_type = null
	_tool = null
	_elapsed_seconds = 0.0
	progress_changed.emit(_target, 0.0, null)
