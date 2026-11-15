@tool
class_name Chunk extends MeshInstance3D

signal mesh_built(time_us: int, vertices: int, faces: int)
signal collision_built(time_us: int)

#var culling_material: Material = ResourceLoader.load("res://world/culling_test_material.tres")

enum TestShape { SINGLE_BLOCK, FULL, CHECKERBOARD }
var test_shape: TestShape = TestShape.CHECKERBOARD

@export var chunk_position: Vector3i = Vector3i(0, 0, 0)
@export_tool_button("Cycle shape") var cycle_action = _cycle_test_shape


var chunk_data: ChunkData
var is_dirty: bool = false

func _ready() -> void:
	chunk_data = ChunkData.new()
	chunk_data.fill_for_testing(chunk_position)
	_rebuild()

func _process(delta: float) -> void:
	if is_dirty:
		_rebuild()
		is_dirty = false

func _cycle_test_shape() -> void:
	chunk_data = ChunkData.new()
	match test_shape:
			TestShape.SINGLE_BLOCK:
				chunk_data.fill_one_cube()
			TestShape.FULL:
				chunk_data.fill_for_testing(chunk_position)
			TestShape.CHECKERBOARD:
				chunk_data.fill_checkerboard()
	match test_shape:
		TestShape.SINGLE_BLOCK:
			test_shape = TestShape.FULL
		TestShape.FULL:
			test_shape = TestShape.CHECKERBOARD
		TestShape.CHECKERBOARD:
			test_shape = TestShape.SINGLE_BLOCK

	_rebuild()

func _rebuild() -> void:
	var start_time = Time.get_ticks_usec()
	var mesher = ChunkMesher.new(chunk_data)
	mesh = mesher.build_mesh()
	var duration = Time.get_ticks_usec() - start_time

	var vertices = mesher.get_vertex_count()
	var faces = mesher.quads
	mesh_built.emit(duration, vertices, faces)
	
	start_time = Time.get_ticks_usec()

	# Create collision shape
	var collision_shape: ConcavePolygonShape3D = mesh.create_trimesh_shape()
	$StaticBody3D/CollisionShape3D.shape = collision_shape
	duration = Time.get_ticks_usec() - start_time
	collision_built.emit(duration)

	#mesh.surface_set_material(0, culling_material)

func _input(event) -> void:
	if event.is_action_pressed("debug_rebuild_chunk"):
		_cycle_test_shape()
				
