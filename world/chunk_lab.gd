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
	_shape_data[TestShape.NORMAL] = fill_normal(Vector3i(0, 4, 0))
	_shape_data[TestShape.SINGLE_BLOCK] = fill_one_cube()
	_shape_data[TestShape.CHECKERBOARD] = fill_checkerboard()
	_shape_data[TestShape.FULL] = fill_full()
	chunk.rebuild(_shape_data.get(test_shape))

# TODO delegate to static helper class
static func fill_one_cube() -> ChunkData:
	var data: ChunkData = TerrainGenerator.empty_chunk.duplicate()
	data.set_block(Vector3i(8, 8, 8), ChunkData.GRASS_ID)
	return data

static func fill_checkerboard() -> ChunkData:
	var data: ChunkData = TerrainGenerator.empty_chunk.duplicate()
	data.foreach(func(coords: Vector3i, _block: int):
		var x: int = coords.x
		var y: int = coords.y
		var z: int = coords.z

		if x % 2 != y % 2 and z % 2 == y % 2:
			data.set_block(coords, ChunkData.STONE_ID)
	)
	return data

static func fill_normal(chunk_position: Vector3i) -> ChunkData:
	return TerrainGenerator.new(3923).generate(chunk_position)

static func fill_full() -> ChunkData:
	return TerrainGenerator.stone_chunk.duplicate()
