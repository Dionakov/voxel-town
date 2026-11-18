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
	_set_empty_chunk_data()
	if debug_ui != null and not Engine.is_editor_hint():
		chunk.mesh_built.connect(debug_ui._on_chunk_mesh_built)
		chunk.collision_built.connect(debug_ui._on_chunk_collision_built)
	_show_test_shape()

func _set_empty_chunk_data() -> void:
	var blocks: PackedByteArray = PackedByteArray()
	blocks.resize(ChunkData.CHUNK_BLOCK_COUNT)
	blocks.fill(ChunkData.AIR_ID)
	var chunk_data: ChunkData = ChunkData.new(blocks, ChunkData.CHUNK_BLOCK_COUNT)
	chunk.chunk_data = chunk_data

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
	_set_empty_chunk_data()
	match test_shape:
		TestShape.SINGLE_BLOCK:
			fill_one_cube()
		TestShape.FULL:
			fill_for_testing(chunk.chunk_position)
		TestShape.CHECKERBOARD:
			fill_checkerboard()
	chunk.rebuild()

# TODO delegate to static helper class
func fill_one_cube() -> void:
	chunk.chunk_data.set_block(Vector3.ZERO, 1)

func fill_checkerboard() -> void:
	chunk.chunk_data.foreach(func(coords: Vector3i, _block: int):
		var x = coords.x
		var y = coords.y
		var z = coords.z

		if x % 2 != y % 2 and z % 2 == y % 2:
			chunk.chunk_data.set_block(coords, ChunkData.STONE_ID)
	)

func fill_for_testing(chunk_position: Vector3i) -> void:
	chunk.chunk_data.foreach(func(coords: Vector3i, block: int):
		var world_coords = chunk.chunk_position * ChunkData.CHUNK_SIZE + coords;
		
		var x = coords.x
		var y = coords.y
		var z = coords.z

		var worldX = world_coords.x
		var worldZ = world_coords.z
		
		var dirt_variation: int = int(3 * sin(worldX * 0.1) + 3 * cos(worldZ * 0.1))
		var stone_y_max = 7 + dirt_variation
		var dirt_y_max = stone_y_max + 3;
		var grass_y_max = dirt_y_max + 1;
		
		if y > grass_y_max:
			block = ChunkData.AIR_ID
		elif y > dirt_y_max:
			block =  ChunkData.GRASS_ID
		elif y > stone_y_max:
			block = ChunkData.DIRT_ID
		else:
			block = ChunkData.STONE_ID
		chunk.chunk_data.set_block(Vector3i(x, y, z), block)
	)
