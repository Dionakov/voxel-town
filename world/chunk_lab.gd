@tool
class_name ChunkLab extends Node3D
## Test bench for one Chunk: fills it with test shapes.

enum TestShape { NORMAL, SINGLE_BLOCK, FULL, CHECKERBOARD }

@export var debug_ui: DebugUi
@export var test_shape: TestShape = TestShape.FULL:
	set(value):
		test_shape = value
		if chunk:
			chunk.rebuild(_shape_data.get(value))
		
@export var chunk: Chunk
@export_tool_button("Rebuild shapes") var rebuild_shapes: Callable = _ready

var _shape_data: Dictionary[TestShape, ChunkData] = {}

func _ready() -> void:
	_shape_data[TestShape.NORMAL] = ChunkHelper.fill_normal(Vector3i(0, 4, 0))
	_shape_data[TestShape.SINGLE_BLOCK] = ChunkHelper.fill_one_cube()
	_shape_data[TestShape.CHECKERBOARD] = ChunkHelper.fill_checkerboard()
	_shape_data[TestShape.FULL] = ChunkHelper.fill_full()
	chunk.rebuild(_shape_data.get(test_shape))
