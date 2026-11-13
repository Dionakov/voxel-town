@tool
extends MeshInstance3D

var culling_material: Material = ResourceLoader.load("res://world/culling_test_material.tres")

@export_tool_button("Refresh") var refresh_action = _ready

# Called when the node enters the scene tree for the first time.
func _ready() -> void:
	var chunk_data = ChunkData.new()
	#chunk_data.fill_one_cube()
	#chunk_data.fill_checkerboard()
	chunk_data.fill_for_testing()
	var start_time = Time.get_ticks_msec()
	mesh = ChunkMesher.build_mesh(chunk_data)
	var duration = Time.get_ticks_msec() - start_time
	print("Refresh took ", duration, "ms")
	var vertices = mesh.get_faces().size()
	print(vertices / 3, " faces and ", vertices, " vertices")
	#mesh.surface_set_material(0, culling_material)
