@tool
class_name ChunkLab extends Node3D
## Test bench for one Chunk: fills it with test shapes.
## Press C (debug_rebuild_chunk) in game, or "Cycle shape" in the Inspector.

enum TestShape { SINGLE_BLOCK, FULL, CHECKERBOARD }

@export var chunk: Chunk
@export var debug_ui: DebugUi
@export var test_shape: TestShape = TestShape.FULL:
	set(value):
		test_shape = value
		if is_node_ready():
			_show_test_shape()
@export_tool_button("Cycle shape") var cycle_action: Callable = cycle_test_shape


func _ready() -> void:
	if debug_ui != null and not Engine.is_editor_hint():
		chunk.mesh_built.connect(debug_ui._on_chunk_mesh_built)
		chunk.collision_built.connect(debug_ui._on_chunk_collision_built)
	_show_test_shape()


func _input(event: InputEvent) -> void:
	if Engine.is_editor_hint():
		return
	if event.is_action_pressed("debug_rebuild_chunk"):
		cycle_test_shape()


func cycle_test_shape() -> void:
	test_shape = ((test_shape + 1) % TestShape.size()) as TestShape


func _show_test_shape() -> void:
	if chunk == null:
		return
	var chunk_data: ChunkData = ChunkData.new()
	match test_shape:
		TestShape.SINGLE_BLOCK:
			chunk_data.fill_one_cube()
		TestShape.FULL:
			chunk_data.fill_for_testing(chunk.chunk_position)
		TestShape.CHECKERBOARD:
			chunk_data.fill_checkerboard()
	chunk.set_chunk_data(chunk_data)
