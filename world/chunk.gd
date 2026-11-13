@tool
extends MeshInstance3D

signal mesh_built(time_ms: int, vertices: int, faces: int)
signal collision_built(time_ms: int)

var culling_material: Material = ResourceLoader.load("res://world/culling_test_material.tres")

enum TestShape { SINGLE_BLOCK, FULL, CHECKERBOARD }
var test_shape: TestShape = TestShape.FULL

@export_tool_button("Refresh") var refresh_action = _rebuild

func _ready() -> void:
	_rebuild()

func _rebuild() -> void:
	var chunk_data = ChunkData.new()
	match test_shape:
			TestShape.SINGLE_BLOCK:
				chunk_data.fill_one_cube()
			TestShape.FULL:
				chunk_data.fill_for_testing()
			TestShape.CHECKERBOARD:
				chunk_data.fill_checkerboard()
	var start_time = Time.get_ticks_msec()
	mesh = ChunkMesher.build_mesh(chunk_data)
	var duration = Time.get_ticks_msec() - start_time
	var vertices = mesh.get_faces().size()
	mesh_built.emit(duration, vertices, vertices / 3)
	
	start_time = Time.get_ticks_msec()

	# Create collision shape
	var collision_shape: ConcavePolygonShape3D = mesh.create_trimesh_shape()
	$StaticBody3D/CollisionShape3D.shape = collision_shape
	duration = Time.get_ticks_msec() - start_time
	collision_built.emit(duration)

	#mesh.surface_set_material(0, culling_material)

func _input(event) -> void:
	if event.is_action_pressed("debug_rebuild_chunk"):
		match test_shape:
			TestShape.SINGLE_BLOCK:
				test_shape = TestShape.FULL
			TestShape.FULL:
				test_shape = TestShape.CHECKERBOARD
			TestShape.CHECKERBOARD:
				test_shape = TestShape.SINGLE_BLOCK
		_rebuild()
				
