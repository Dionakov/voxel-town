@tool
class_name ChunkLab extends Node3D
## Test bench for one Chunk: fills it with test shapes.

enum TestShape { NORMAL, SINGLE_BLOCK, FULL, CHECKERBOARD, ONE_BLOCK_ON_FLOOR, ONE_BLOCK_STEP, INSIDE_CORNER, ONE_BLOCK_PIT, TWO_BLOCK_WIDE_TUNNEL, BORDER_CROSSING }

const CHUNK_SCENE: PackedScene = preload("res://world/chunks/chunk.scn")
## Chunks drawn next to the lab chunk for BORDER_CROSSING, so its seams can be checked (Part 4.4).
const BORDER_NEIGHBOR_OFFSETS: Array[Vector3i] = [Vector3i(1, 0, 0), Vector3i(0, 0, 1), Vector3i(1, 0, 1)]

@export var debug_ui: DebugUi
@export var test_shape: TestShape = TestShape.FULL:
	set(value):
		test_shape = value
		_rebuild()
## Part 4.3: off = every quad is cut along the same diagonal, to compare.
@export var quad_flip_enabled: bool = true:
	set(value):
		quad_flip_enabled = value
		ChunkMesher.quad_flip_enabled = value
		_rebuild()
@export var chunk: Chunk
@export_tool_button("Rebuild shapes") var rebuild_shapes: Callable = _build_shapes_and_rebuild

var _shape_data: Dictionary[TestShape, ChunkData] = {}
## Created at runtime (also in the editor), never owned: they are not saved in the scene.
var _neighbor_chunks: Array[Chunk] = []

func _ready() -> void:
	_build_shapes_and_rebuild()

func _build_shapes_and_rebuild() -> void:
	_shape_data[TestShape.NORMAL] = ChunkHelper.fill_normal(Vector3i(0, 4, 0))
	_shape_data[TestShape.SINGLE_BLOCK] = ChunkHelper.fill_one_cube()
	_shape_data[TestShape.FULL] = ChunkHelper.fill_full()
	_shape_data[TestShape.CHECKERBOARD] = ChunkHelper.fill_checkerboard()
	_shape_data[TestShape.ONE_BLOCK_ON_FLOOR] = ChunkHelper.fill_one_block_on_floor()
	_shape_data[TestShape.ONE_BLOCK_STEP] = ChunkHelper.fill_one_block_step()
	_shape_data[TestShape.INSIDE_CORNER] = ChunkHelper.fill_inside_corner()
	_shape_data[TestShape.ONE_BLOCK_PIT] = ChunkHelper.fill_one_block_pit()
	_shape_data[TestShape.TWO_BLOCK_WIDE_TUNNEL] = ChunkHelper.fill_two_block_wide_tunnel()
	_shape_data[TestShape.BORDER_CROSSING] = ChunkHelper.fill_border_crossing()
	_rebuild()

## The setters run while the scene loads too, before _ready() and maybe before chunk is set.
func _rebuild() -> void:
	if not is_node_ready() or chunk == null or not _shape_data.has(test_shape):
		return
	chunk.rebuild(_shape_data[test_shape])

	for neighbor: Chunk in _neighbor_chunks:
		neighbor.queue_free()
	_neighbor_chunks.clear()
	if test_shape != TestShape.BORDER_CROSSING:
		return
	for offset: Vector3i in BORDER_NEIGHBOR_OFFSETS:
		var neighbor: Chunk = CHUNK_SCENE.instantiate() as Chunk
		add_child(neighbor)
		neighbor.position = chunk.position + Vector3(offset * ChunkData.CHUNK_SIZE)
		neighbor.rebuild(ChunkHelper.fill_border_crossing(offset))
		_neighbor_chunks.append(neighbor)
